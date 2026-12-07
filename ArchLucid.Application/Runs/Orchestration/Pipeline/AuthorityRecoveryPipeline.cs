using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Runs.Orchestration.Pipeline;

/// <summary>Queued Authority recovery using the same stages, hydration and publish gate as inline execution.</summary>
public sealed class AuthorityRecoveryPipeline(
    IAnalysisRecoveryRepository checkpoints,
    IArchLucidUnitOfWorkFactory transactions,
    AuthorityPipelineStagesExecutor executor,
    IOptionsMonitor<AnalysisStageExecutionOptions> options,
    TimeProvider clock,
    ILogger<AuthorityRecoveryPipeline> logger,
    IOptionsMonitor<IntegrationEventsOptions> integrationOptions,
    AnalysisDependencyConfiguration? dependencies = null,
    IAuditRepository? dependencyAudit = null,
    PreSealFindingConflictReviewService? conflictReview = null,
    IAuthorityFindingsReviewDraftRepository? reviewDrafts = null,
    AuthorityTopologyRuntimeShadow? topologyShadow = null)
{
    private const string Pipeline = "authority";
    private const string Publish = AnalysisDependencyGraphs.AuthorityPublish;
    private static readonly string[] ResumableStages =
    [
        AuthorityPipelineStageNames.ContextIngestion, AuthorityPipelineStageNames.Graph, AuthorityPipelineStageNames.Findings
    ];

    internal async Task<bool> IsPublishedAsync(ScopeContext scope, RunRecord run, CancellationToken ct)
    {
        AnalysisRecoveryClaim? claim = await checkpoints.ReadAsync(Key(scope, run.RunId, Publish), ct);

        if (claim is not { State: "succeeded" })
            return false;

        if (run.GoldenManifestId is not Guid manifest || run.ArtifactBundleId is null ||
            !string.Equals(claim.ResultReference, manifest.ToString("D"), StringComparison.Ordinal))
            throw new ConflictException("Authority checkpoint does not match the committed run anchor.");

        return true;
    }

    internal async Task<RunRecord> ExecuteAsync(
        AuthorityPipelineContext context,
        Func<IArchLucidUnitOfWork, CancellationToken, Task> prepare,
        Func<IArchLucidUnitOfWork, CancellationToken, Task<RunRecord>> publish,
        CancellationToken caller,
        bool resumeApprovedPreSealReview = false,
        Func<IArchLucidUnitOfWork?, CancellationToken, Task>? validateManualRetry = null)
    {
        if (!integrationOptions.CurrentValue.TransactionalOutboxEnabled &&
            !string.IsNullOrWhiteSpace(integrationOptions.CurrentValue.QueueOrTopicName))
            throw new ConflictException("Authority recovery requires transactional integration publishing.");

        // Identity is pinned to the persisted work payload, not a recalculated or newly licensed input.
        string version = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new { Protocol = 1, Engine = typeof(AuthorityRecoveryPipeline).Module.ModuleVersionId, context.Request },
            AuditJsonSerializationOptions.Instance)));

        AnalysisStageExecutionOptions policy = options.CurrentValue;
        bool versioned = policy.EnableDependencyAwareAnalysisReuse && dependencies is not null;
        bool useGraph = versioned && policy.EnableAnalyticalDependencyGraph;
        ProjectScopeKey scope = ProjectScopeKey.From(context.Scope);
        AnalysisDependencyExecution? planner = versioned && (useGraph || policy.ObserveAnalyticalDependencyGraph)
            ? new(AnalysisDependencyGraphs.Authority, scope, context.Run.RunId) : null;

        if (useGraph && dependencyAudit is null)
            throw new AnalysisDependencyRejectionException(Publish, "dependency_provider_unavailable");

        Dictionary<string, (string Version, string Result)> inputs = new(StringComparer.Ordinal);
        context.RebuildGraphForDependencyChange = versioned;
        context.CaptureTopologyShadowInput = versioned && !useGraph && topologyShadow?.IsSelected(context.Run.RunId) == true;

        IEnumerable<string> orderedStages = useGraph ? planner!.Order.Where(stage => stage != Publish) : ResumableStages;

        foreach (string stage in orderedStages)
        {
            await ExecuteBoundaryAsync(stage, async (lease, uow, binding, decision, token) =>
            {
                if (stage == AuthorityPipelineStageNames.ContextIngestion)
                {
                    await prepare(uow, token);
                    using IDisposable pins = executor.BeginRecoveryGovernanceScope(context);
                    await executor.ExecuteRecoveryStageAsync(context, stage, token);
                }
                else
                {
                    using IDisposable pins = executor.BeginRecoveryGovernanceScope(context);
                    await executor.ExecuteRecoveryStageAsync(context, stage, token);
                }

                string output = RequireOutput(context, stage);

                if (output.Length == 0)
                    throw new ConflictException($"Authority stage '{stage}' returned without a durable output.");

                EnsureCoverage(stage);
                if (stage == AuthorityPipelineStageNames.Findings && context.PreSealFindingsDraftId is not null)
                {
                    if (reviewDrafts is null || conflictReview is null)
                        throw new ConflictException("Authority pre-seal draft storage is not configured.");

                    FindingsSnapshot draftSnapshot = context.FindingsSnapshot!;
                    FindingsSnapshotAuthorityMerger.PreparePreSealReviewDraft(draftSnapshot);
                    await reviewDrafts.InsertAsync(scope, draftSnapshot, uow, token);
                }

                await VerifyPublicationInputsAsync(stage, uow, token);
                await AppendLineageAsync(stage, binding, decision, output, lease, uow, token);
                await lease.CompleteAsync(output, uow, token);
                token.ThrowIfCancellationRequested();
                await uow.CommitAsync(token);
            });

            if (stage == AuthorityPipelineStageNames.Findings && context.TopologyShadowAnalysisContext is { } shadowInput)
            {
                context.TopologyShadowAnalysisContext = null;
                if (topologyShadow is not null && context.ExecutionBudget is { } runBudget &&
                    runBudget.CanSpendAdvisoryTime(AuthorityTopologyRuntimeShadow.RequiredRemaining))
                    await topologyShadow.ObserveAsync(context, shadowInput,
                        () => executor.BeginRecoveryGovernanceScope(context), runBudget.Token);
            }
        }

        // Wait for human review before acquiring the publication lease or spending its attempt.
        FindingsSnapshot? reviewed = null;
        if (context.PreSealFindingsDraftId is not null)
        {
            // A redelivery can arrive after the receipt was committed. Only the separate
            // authorized execute may enter publication for this draft.
            if (!resumeApprovedPreSealReview)
                throw PreSealFindingConflictReviewService.AwaitingReview();

            if (conflictReview is null || !policy.EnablePreSealFindingConflictReview || context.FindingsSnapshot is not { } draft)
                throw new ConflictException("Authority pre-seal review is not configured.");

            var approved = await conflictReview.RequireApprovalsAsync(scope, draft, context.ExecutionBudget!.Token);
            if (approved.Count == 0)
                throw new ConflictException("The approved pre-seal findings checkpoint is no longer current.");
            reviewed = PreSealFindingConflictReviewService.ForPublication(draft, approved);
            if (versioned && reviewed.GenerationStatus != FindingsSnapshotGenerationStatus.Complete)
                throw new AnalysisDependencyRejectionException(AuthorityPipelineStageNames.Findings, "incomplete_findings");
        }

        if (resumeApprovedPreSealReview && reviewed is null)
            throw new ConflictException("The approved pre-seal findings checkpoint is no longer current.");

        await ExecuteBoundaryAsync(Publish, async (lease, uow, binding, decision, token) =>
        {
            using IDisposable pins = executor.BeginRecoveryGovernanceScope(context);
            if (reviewed is not null)
            {
                context.FindingsSnapshot = reviewed;
                await executor.PersistReviewedFindingsAsync(context, token);
            }

            await executor.ExecuteRecoveryStageAsync(context, AuthorityPipelineStageNames.Decisioning, token);
            await executor.ExecuteRecoveryStageAsync(context, AuthorityPipelineStageNames.Artifacts, token);
            context.ExecutionBudget!.EnsureCanContinue("authority.finalize");
            if (reviewed is not null && !versioned)
            {
                var saved = inputs[AuthorityPipelineStageNames.Findings];
                if (!await checkpoints.IsCurrentAsync(Key(context.Scope, context.Run.RunId, AuthorityPipelineStageNames.Findings),
                    saved.Version, saved.Result, uow, token))
                    throw new AnalysisDependencyRejectionException(Publish, "upstream_changed_during_execution");
            }

            await VerifyPublicationInputsAsync(Publish, uow, token);
            // Artifacts above are provisional in this UOW. The run-row check revalidates the generation
            // before any committed seal, without holding the lock through expensive synthesis work.
            if (validateManualRetry is not null)
                await validateManualRetry(uow, token);

            string manifestId = context.Run.GoldenManifestId!.Value.ToString("D");
            await AppendLineageAsync(Publish, binding, decision, manifestId, lease, uow, token);
            await lease.CompleteAsync(manifestId, uow, token);
            using IDisposable publication = lease.EnterSqlFence();
            await publish(uow, token);
        });

        return context.Run;

        async Task ExecuteBoundaryAsync(
            string stage, Func<AnalysisRecoveryLease, IArchLucidUnitOfWork, AnalysisDependencyBinding?, AnalysisDependencyDecision?, CancellationToken, Task> work)
        {
            AnalysisExecutionBudget budget = context.ExecutionBudget!;
            budget.EnsureCanContinue(stage);
            if (validateManualRetry is not null)
                await validateManualRetry(null, budget.Token);

            AnalysisRecoveryStageKey key = Key(context.Scope, context.Run.RunId, stage);
            var (stageVersion, binding) = await StageVersionAsync(stage, budget.Token);
            AnalysisDependencyDecision? decision = null;
            AnalysisRecoveryClaim? previous = versioned ? await checkpoints.ReadAsync(key, budget.Token) : null;

            if (binding is not null)
            {
                string? rejection = AnalysisDependencyFingerprint.Rejection(previous, stageVersion, true, true);
                decision = planner!.Observe(stage, binding, rejection, rejection is null, useGraph, logger);
            }

            await using AnalysisRecoveryLease lease = await AnalysisRecoveryLease.AcquireAsync(
                checkpoints, key, stageVersion, options.CurrentValue.RecoveryMaxAttempts, clock, budget.Token,
                replaceAuthorityInputs: versioned);
            inputs[stage] = (stageVersion, string.Empty);

            if (lease.IsComplete)
            {
                if (stage == Publish)
                    throw new AnalysisRecoveryLeaseLostException(stage); // Reload the committed header on redelivery.

                bool hydrated;
                if (stage == AuthorityPipelineStageNames.Findings &&
                    PreSealFindingConflictReviewService.TryParseDraftReference(lease.Claim.ResultReference, out Guid draftId))
                {
                    if (!policy.EnablePreSealFindingConflictReview || reviewDrafts is null)
                        throw new ConflictException("Authority pre-seal draft storage is not configured.");

                    context.FindingsSnapshot = await budget.ExecuteAsync($"authority.{stage}",
                        token => PreSealFindingConflictReviewService.ReadDraftAsync(reviewDrafts, scope, context.Run, draftId, token),
                        budget.Token);
                    hydrated = context.FindingsSnapshot is not null;
                    context.PreSealFindingsDraftId = hydrated ? draftId : null;
                }
                else
                {
                    if (!string.Equals(lease.Claim.ResultReference, RequireOutput(context, stage), StringComparison.Ordinal))
                        throw new AnalysisRecoveryLeaseLostException(stage); // Another worker committed after our header read.

                    hydrated = await budget.ExecuteAsync($"authority.{stage}",
                        token => executor.HydrateRecoveryStageAsync(context, stage, token), budget.Token);
                }

                if (versioned && AnalysisDependencyFingerprint.Rejection(lease.Claim, stageVersion, hydrated, true) is { } reason)
                    throw new AnalysisDependencyRejectionException(stage, reason);

                if (!hydrated)
                    throw new ConflictException($"The saved Authority output for stage '{stage}' is missing.");

                if (stage == AuthorityPipelineStageNames.Findings && context.PreSealFindingsDraftId is null &&
                    context.FindingsSnapshot is { } savedFindings &&
                    AuthorityAnalysisCoverage.HasCommitBlockingFailures(savedFindings))
                    throw new AnalysisDependencyRejectionException(stage, "incomplete_findings");

                EnsureCoverage(stage);
                inputs[stage] = (stageVersion, lease.Claim.ResultReference!);
                planner?.Record(stage, stageVersion, lease.Claim.ResultReference!, lease.Claim.Fence);
                logger.LogInformation("Reused Authority analysis checkpoint. RunId={RunId} Stage={Stage}",
                    context.Run.RunId, stage);

                return;
            }

            if (versioned)
            {
                logger.LogInformation("Authority stage recomputation. RunId={RunId} Stage={Stage} Reason={Reason}",
                    context.Run.RunId, stage,
                    previous is null ? "checkpoint_missing" : previous.InputVersion != stageVersion
                        ? "stale_dependencies" : "checkpoint_not_successful");
            }

            try
            {
                await using IArchLucidUnitOfWork uow = await transactions.CreateAsync(lease.Token);
                context.RecoveryUnitOfWork = uow;
                await work(lease, uow, binding, decision, lease.Token);

                if (stage != Publish)
                {
                    string output = RequireOutput(context, stage);
                    inputs[stage] = (stageVersion, output);
                    planner?.Record(stage, stageVersion, output, lease.Claim.Fence);
                }
            }
            catch (Exception ex)
            {
                bool interrupted = caller.IsCancellationRequested || ex is AuthorityManualRetryStoppedException;
                Exception outcome = !budget.IsExpired && !interrupted && lease.Token.IsCancellationRequested
                    ? new AnalysisRecoveryLeaseLostException(stage) : ex;

                try
                {
                    await lease.ReleaseAfterFailureAsync(outcome, interrupted);
                }
                catch (Exception releaseFailure)
                {
                    logger.LogWarning(releaseFailure, "Authority claim cleanup deferred until lease expiry. Stage={Stage}", stage);
                }

                if (!ReferenceEquals(outcome, ex))
                    throw outcome;

                throw;
            }
            finally
            {
                context.RecoveryUnitOfWork = null;
            }
        }

        async Task<(string Version, AnalysisDependencyBinding? Binding)> StageVersionAsync(string stage, CancellationToken token)
        {
            if (!versioned)
            {
                return (stage == AuthorityPipelineStageNames.ContextIngestion
                ? version
                : Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
                {
                    RequestVersion = version,
                    context.Run.PinnedPolicyPackIdsHashSha256,
                    context.Run.PinnedEvidencePackagePinsHashSha256,
                    context.Run.PinnedArchitectureVersionContentHashSha256,
                    context.Run.PinnedKnowledgeModelContentHashSha256
                }, AuditJsonSerializationOptions.Instance))), null);
            }

            var run = context.Run;
            string effective = await dependencies!.ForAuthorityAsync(stage, context, token);
            var pins = stage == AuthorityPipelineStageNames.ContextIngestion ? null : new
            {
                run.PinnedPolicyPackIdsHashSha256, run.PinnedEvidencePackagePinsHashSha256,
                run.PinnedArchitectureVersionContentHashSha256, run.PinnedKnowledgeModelContentHashSha256,
                run.EngineProvenanceJson,
            };
            var binding = planner is null ? null : BindStageInputs(planner, stage, version, effective, run);

            if (useGraph)
                return (binding!.InputVersion, binding);

            // Preserve the v2 digest exactly for older and shadow-mode work.
            string[] prerequisites = stage switch
            {
                AuthorityPipelineStageNames.Graph => [AuthorityPipelineStageNames.ContextIngestion],
                AuthorityPipelineStageNames.Findings => [AuthorityPipelineStageNames.ContextIngestion, AuthorityPipelineStageNames.Graph],
                Publish => ResumableStages,
                _ => [],
            };
            return (AnalysisDependencyFingerprint.Create(scope, stage, version, effective, pins,
                prerequisites.Select(name => new { Name = name, inputs[name].Version, inputs[name].Result }).ToArray()), binding);
        }

        Task AppendLineageAsync(string stage, AnalysisDependencyBinding? binding, AnalysisDependencyDecision? decision,
            string output, AnalysisRecoveryLease lease, IArchLucidUnitOfWork uow, CancellationToken token) => useGraph
            ? AnalysisDependencyAudit.AppendAsync(dependencyAudit!, clock, Key(context.Scope, context.Run.RunId, stage),
                binding!, decision!.Action == AnalysisDependencyAction.Reuse ? new(AnalysisDependencyAction.Recompute, "checkpoint_changed_during_claim") : decision,
                output, lease.Claim.Fence, uow, token)
            : Task.CompletedTask;

        void EnsureCoverage(string stage)
        {
            if (versioned && stage == AuthorityPipelineStageNames.Findings &&
                context.FindingsSnapshot?.GenerationStatus != FindingsSnapshotGenerationStatus.Complete &&
                context.PreSealFindingsDraftId is null)
                throw new AnalysisDependencyRejectionException(stage, "incomplete_findings");
        }

        async Task VerifyPublicationInputsAsync(string stage, IArchLucidUnitOfWork uow, CancellationToken token)
        {
            if (!versioned)
                return;

            foreach (var (name, binding) in inputs)
            {
                // Recheck the effective inputs and lock the persisted upstream result until this commit.

                if (binding.Version != (await StageVersionAsync(name, token)).Version)
                    throw new AnalysisDependencyRejectionException(stage, "inputs_changed_during_execution");

                if (name != stage && !await checkpoints.IsCurrentAsync(
                    Key(context.Scope, context.Run.RunId, name), binding.Version, binding.Result, uow, token))
                    throw new AnalysisDependencyRejectionException(stage, "upstream_changed_during_execution");
            }
        }
    }

    internal async Task MaterializeHandoffAsync(
        ScopeContext scope, RunRecord run, Func<IArchLucidUnitOfWork?, CancellationToken, Task> materialize, CancellationToken ct)
    {
        if (!options.CurrentValue.EnableDurableAuthorityRecovery || !await IsPublishedAsync(scope, run, ct))
        {
            await materialize(null, ct);

            return;
        }

        string manifest = run.GoldenManifestId!.Value.ToString("D");
        string version = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(manifest)));
        AnalysisStageExecutionOptions policy = options.CurrentValue;
        using AnalysisExecutionBudget budget = new(policy, clock, policy.GetStageTimeout("authority.agent_handoff"), ct);
        await using AnalysisRecoveryLease lease = await AnalysisRecoveryLease.AcquireAsync(
            checkpoints, Key(scope, run.RunId, "agent_handoff"), version, policy.RecoveryMaxAttempts, clock, budget.Token);

        if (lease.IsComplete)
            return;

        try
        {
            await using IArchLucidUnitOfWork uow = await transactions.CreateAsync(lease.Token);
            await materialize(uow, lease.Token);
            await lease.CompleteAsync(manifest, uow, lease.Token);
            lease.Token.ThrowIfCancellationRequested();
            await uow.CommitAsync(lease.Token);
        }
        catch (Exception ex)
        {
            try
            {
                await lease.ReleaseAfterFailureAsync(ex, !budget.IsExpired &&
                    (ct.IsCancellationRequested || lease.Token.IsCancellationRequested));
            }
            catch (Exception cleanup)
            {
                logger.LogWarning(cleanup, "Authority handoff claim cleanup deferred until lease expiry.");
            }

            throw;
        }
    }

    internal static AnalysisDependencyBinding BindStageInputs(
        AnalysisDependencyExecution execution, string stage, string version, string configuration, RunRecord run)
    {
        // Intake does not consume run pins. Graph and downstream outputs also stamp or attest those pins.
        RunRecord? pinned = stage == AuthorityPipelineStageNames.ContextIngestion ? null : run;
        return execution.BindInputs(stage, new
        {
            RequestAndEngine = version,
            Configuration = configuration,
            Policy = pinned?.PinnedPolicyPackIdsHashSha256,
            Evidence = pinned?.PinnedEvidencePackagePinsHashSha256,
            Architecture = pinned?.PinnedArchitectureVersionContentHashSha256,
            Knowledge = pinned?.PinnedKnowledgeModelContentHashSha256,
            EngineProvenance = pinned?.EngineProvenanceJson,
        });
    }

    internal static AnalysisRecoveryStageKey Key(ScopeContext scope, Guid runId, string stage) =>
        new(ProjectScopeKey.From(scope), Pipeline, runId, stage);

    private static string RequireOutput(AuthorityPipelineContext context, string stage)
    {
        if (stage == AuthorityPipelineStageNames.Findings && context.PreSealFindingsDraftId is Guid draftId)
            return PreSealFindingConflictReviewService.DraftReference(draftId);

        RunRecord run = context.Run;
        Guid? id = stage switch
        {
            AuthorityPipelineStageNames.ContextIngestion => run.ContextSnapshotId,
            AuthorityPipelineStageNames.Graph => run.GraphSnapshotId,
            AuthorityPipelineStageNames.Findings => run.FindingsSnapshotId,
            _ => throw new ArgumentOutOfRangeException(nameof(stage))
        };

        return id is Guid output && output != Guid.Empty ? output.ToString("D") : string.Empty;
    }
}
