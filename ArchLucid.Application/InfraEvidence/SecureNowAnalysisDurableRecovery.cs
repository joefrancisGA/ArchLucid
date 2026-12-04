using System.Security.Cryptography;
using System.Text;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Admits snapshot-bound analysis and resumes it without refreshing its absolute deadline.</summary>
public sealed class SecureNowAnalysisDurableRecovery(
    ISecureNowAnalysisRecoveryJobs jobs, IAnalysisRecoveryRepository checkpoints,
    IOptionsMonitor<AnalysisStageExecutionOptions> options, TimeProvider clock,
ILogger<SecureNowAnalysisDurableRecovery> logger, SecureNowResourceCoverageArtifact? coverageArtifact = null,
    CoverageEngineeringRecorder? coverageEngineering = null, IAuditRepository? dependencyAudit = null,
    IArchLucidUnitOfWorkFactory? transactions = null)
{
    private static readonly string Version = Convert.ToHexString(SHA256.HashData(
        Encoding.UTF8.GetBytes($"securenow-recovery-v1:{typeof(SecureNowAnalysisDurableRecovery).Module.ModuleVersionId:D}")));

    private static readonly string DependencyVersion = AnalysisDependencyFingerprint.Digest(new { Version, Schema = 2 });

    private static readonly string GraphVersion = AnalysisDependencyFingerprint.Digest(new
    {
        Version, Prelude = AnalysisDependencyGraphs.SecurePrelude.Version,
        Full = AnalysisDependencyGraphs.SecureFull.Version, Carry = AnalysisDependencyGraphs.SecureCarry.Version,
    });

    private static string SelectedVersion(AnalysisStageExecutionOptions policy) =>
        !policy.EnableDependencyAwareAnalysisReuse ? Version
        : policy.EnableAnalyticalDependencyGraph ? GraphVersion : DependencyVersion;

    internal SecureNowAnalysisRecoveryAdmission? PrepareAdmission(bool fullRecompute)
    {
        AnalysisStageExecutionOptions policy = options.CurrentValue;

        return policy.EnableDurableSecureNowRecovery
            ? new SecureNowAnalysisRecoveryAdmission(SelectedVersion(policy), fullRecompute, (int)policy.GetSecureNowRunTimeout().TotalSeconds)
            : null;
    }

    /// <summary>Repair an inventory handoff gap using the same admission policy as snapshot materialization.</summary>
    public async Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ReconcileInventoryAdmissionsAsync(
        Guid tenantId, bool fullRecompute, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var admission = PrepareAdmission(fullRecompute);
        if (admission is null)
            return [];

        return await jobs.ReconcileInventoryAdmissionsAsync(tenantId, admission, ct);
    }

    internal async Task<SecureNowAnalysisRecoveryJob> AdmitAsync(
        ScopeContext scope, Guid snapshotId, string? subscriptionId, bool fullRecompute, CancellationToken ct)
    {
        DateTime admittedUtc = clock.UtcNowDateTime();
        AnalysisStageExecutionOptions policy = options.CurrentValue;

        return await jobs.AdmitAsync(ProjectScopeKey.From(scope), snapshotId, subscriptionId, fullRecompute, SelectedVersion(policy),
            admittedUtc, admittedUtc + policy.GetSecureNowRunTimeout(), ct);
    }

    internal async Task ExecuteAsync(SecureNowAnalysisRecoveryJob job,
        Func<AnalysisExecutionBudget, CancellationToken, Task> execute, CancellationToken caller)
    {
        // Use the durable admission in the active project, not authority copied from a delivery.
        ProjectScopeKey scope = SecureNowRecoverySession.Scope(job);
        SecureNowAnalysisRecoveryJob? admitted = await jobs.TryGetAsync(scope, job.SnapshotId, caller);
        if (admitted is null || !scope.Matches(admitted.TenantId, admitted.WorkspaceId, admitted.ProjectId)
            || admitted.SnapshotId != job.SnapshotId || admitted.InputVersion != job.InputVersion
            || admitted.SubscriptionId != job.SubscriptionId || admitted.FullRecompute != job.FullRecompute
            || admitted.AdmittedUtc != job.AdmittedUtc || admitted.DeadlineUtc != job.DeadlineUtc)
            throw new ConflictException("SecureNow recovery delivery does not match its scoped admission.");

        job = admitted;
        if (job.Outcome is { } outcome)
        {
            if (outcome != AnalysisStageOutcome.Succeeded)
                throw new AnalysisStageExecutionException("securenow.job", outcome);

            return;
        }

        AnalysisRecoveryStageKey key = new(scope, "securenow", job.SnapshotId, "job");
        AnalysisRecoveryClaim? prior = await checkpoints.ReadAsync(key, caller);

        if (prior is { State: "succeeded" })
        {
            if (!string.Equals(prior.InputVersion, job.InputVersion, StringComparison.Ordinal))
                throw new ConflictException("Pinned inputs do not match the saved SecureNow analysis job.");

            await jobs.RecordOutcomeAsync(job, AnalysisStageOutcome.Succeeded, caller);
            await ObserveCompletedCoverageAsync(job, prior, caller);

            return;
        }

        TimeSpan remaining = job.DeadlineUtc - clock.UtcNowDateTime();

        if (remaining <= TimeSpan.Zero)
        {
            await jobs.RecordOutcomeAsync(job, AnalysisStageOutcome.TimedOut, caller);
            throw new AnalysisStageExecutionException("securenow.job", AnalysisStageOutcome.TimedOut);
        }

        AnalysisStageExecutionOptions policy = options.CurrentValue;
        using AnalysisExecutionBudget admissionBudget = new(policy, clock, remaining, caller);
        AnalysisRecoveryLease lease;

        try
        {
            lease = await AnalysisRecoveryLease.AcquireAsync(checkpoints, key, job.InputVersion,
                policy.RecoveryMaxAttempts, clock, admissionBudget.Token);
        }
        catch (AnalysisStageExecutionException ex) when (ex.Outcome == AnalysisStageOutcome.RetryExhausted)
        {
            await jobs.RecordOutcomeAsync(job, AnalysisStageOutcome.RetryExhausted, caller);
            throw;
        }

        await using (lease)
        {
            if (!lease.IsComplete)
            {
                try
                {
                    bool useGraph = string.Equals(GraphVersion, job.InputVersion, StringComparison.Ordinal);
                    bool versioned = useGraph || string.Equals(DependencyVersion, job.InputVersion, StringComparison.Ordinal);

                    if (useGraph && (dependencyAudit is null || transactions is null))
                        throw new AnalysisDependencyRejectionException("securenow.job", "dependency_provider_unavailable");

                    if (!versioned && !string.Equals(Version, job.InputVersion, StringComparison.Ordinal))
                        throw new AnalysisStageExecutionException("securenow.job", AnalysisStageOutcome.Failed);

                    admissionBudget.EnsureCanContinue("securenow.job");
                    using AnalysisExecutionBudget budget = new(policy, clock,
                        job.DeadlineUtc - clock.UtcNowDateTime(), lease.Token);
                    budget.RecoverySession = new SecureNowRecoverySession(checkpoints, job, policy.RecoveryMaxAttempts,
                        clock, logger, caller, versioned, useGraph,
                        versioned && policy.ObserveAnalyticalDependencyGraph, dependencyAudit, transactions,
                        coverageArtifact);
                    using IDisposable fence = lease.EnterSqlFence(job.AdmittedUtc);
                    await execute(budget, lease.Token);
                    budget.EnsureCanContinue("securenow.job");
                    string reference = budget.RecoverySession.Receipt is { } receipt
                        ? System.Text.Json.JsonSerializer.Serialize(receipt) : job.SnapshotId.ToString("D");
                    await budget.RecoverySession.CompleteJobAsync(lease, key, reference);
                }
                catch (Exception ex)
                {
                    using CancellationTokenSource cleanup = new(TimeSpan.FromSeconds(5), clock);
                    bool interrupted = caller.IsCancellationRequested;
                    Exception failure = !admissionBudget.IsExpired && !interrupted && lease.Token.IsCancellationRequested
                        ? new AnalysisRecoveryLeaseLostException(key.Stage) : ex;
                    await lease.ReleaseAfterFailureAsync(failure, interrupted);

                    if (!interrupted && !(failure is AnalysisRecoveryLeaseLostException || SqlTransientDetector.IsTransient(failure)))
                    {
                        string terminalOutcome = admissionBudget.IsExpired ? AnalysisStageOutcome.TimedOut
                            : failure is AnalysisStageExecutionException stageFailure &&
                              stageFailure.Outcome is AnalysisStageOutcome.TimedOut or AnalysisStageOutcome.RetryExhausted
                                ? stageFailure.Outcome : AnalysisStageOutcome.Failed;
                        await jobs.RecordOutcomeAsync(job, terminalOutcome, cleanup.Token);
                    }

                    throw;
                }
            }

            await jobs.RecordOutcomeAsync(job, AnalysisStageOutcome.Succeeded, caller);

            if (coverageEngineering is not null && coverageArtifact is not null)
                await ObserveCompletedCoverageAsync(job, await checkpoints.ReadAsync(key, caller), caller);
        }
    }

    private async Task ObserveCompletedCoverageAsync(
        SecureNowAnalysisRecoveryJob job, AnalysisRecoveryClaim? claim, CancellationToken ct)
    {
        if (coverageEngineering is null || coverageArtifact is null || claim is not { State: "succeeded", ResultReference: { } reference }
            || claim.InputVersion != job.InputVersion || !reference.StartsWith('{'))
            return;

        SecureNowDependencyReceipt? receipt;

        try
        {
            receipt = System.Text.Json.JsonSerializer.Deserialize<SecureNowDependencyReceipt>(reference);
        }
        catch (System.Text.Json.JsonException)
        {
            return;
        }

        if (receipt is not { Schema: SecureNowDependencyReceipt.CurrentSchema } || receipt.SnapshotId != job.SnapshotId ||
            receipt.ResourceAnalysisCoverageModuleBuildId != FourRealityDriftResourceCoverage.ModuleBuildId)
            return;

        var project = SecureNowRecoverySession.Scope(job);
        var detail = await coverageArtifact.TryReadAsync(
            ProjectSnapshotScopeKey.Create(project, job.SnapshotId), receipt.ResourceAnalysisCoverageDigest, ct);
        // A later authorized evaluation at a different input version is a distinct assessment of the same evidence.
        string assessmentDigest = AnalysisDependencyFingerprint.Create(project, "securenow.coverage.engineering",
            job.SnapshotId, job.InputVersion);
        Guid assessmentId = new(Convert.FromHexString(assessmentDigest[..32]));
        await coverageEngineering.TryObserveAsync(project, "securenow", assessmentId, job.AdmittedUtc, detail, ct);
    }
}
