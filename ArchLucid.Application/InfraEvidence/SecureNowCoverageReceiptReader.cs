using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Read-only adapter for the verified resource coverage used in the path report and the same snapshot's diagram.</summary>
public sealed class SecureNowCoverageReceiptReader(
    ISecureNowAnalysisRecoveryJobs? recoveryJobs = null, IAnalysisRecoveryRepository? checkpoints = null,
    SecureNowDependencyInputs? dependencyInputs = null, SecureNowResourceCoverageArtifact? coverageArtifact = null)
{
    internal async Task<(SecureNowAnalysisRecoveryJob? Job, AnalysisRecoveryClaim? Claim,
        string? Rejection, bool Verified, bool ResourceGap, ResourceAnalysisCoverageDetail? Detail,
        SecureNowDependencyReceipt? VerifiedReceipt)> ReadAsync(
        ScopeContext scope, AzureInventorySnapshotRecord snapshot, CancellationToken ct)
    {
        if (snapshot.TenantId != scope.TenantId || snapshot.WorkspaceId != scope.WorkspaceId ||
            snapshot.ProjectId != scope.ProjectId || snapshot.SnapshotId == Guid.Empty)
            return default;

        ProjectScopeKey project = ProjectScopeKey.From(scope);
        SecureNowAnalysisRecoveryJob? job = recoveryJobs is null ? null
            : await recoveryJobs.TryGetAsync(project, snapshot.SnapshotId, ct);
        AnalysisRecoveryClaim? claim = job is null || checkpoints is null ? null
            : await checkpoints.ReadAsync(new AnalysisRecoveryStageKey(project, "securenow", snapshot.SnapshotId, "job"), ct);

        if (job?.Outcome != "succeeded" || claim is not { State: "succeeded", ResultReference: { } reference } ||
            claim.InputVersion != job.InputVersion || !reference.StartsWith('{') || dependencyInputs is null)
            return (job, claim, null, false, false, null, null);

        var verified = await dependencyInputs.ReadVerifiedReportReceiptAsync(scope, snapshot, reference, ct);

        if (verified.Receipt is not { } receipt)
            return (job, claim, verified.Rejection, false, false, null, null);

        var detail = receipt.ResourceAnalysisCoverageModuleBuildId == FourRealityDriftResourceCoverage.ModuleBuildId
            && coverageArtifact is not null
            ? await coverageArtifact.TryReadAsync(
                ProjectSnapshotScopeKey.Create(project, snapshot.SnapshotId), receipt.ResourceAnalysisCoverageDigest, ct)
            : null;
        return (job, claim, null, true, receipt.ResourceAnalysisCoverageIncomplete is not false || detail is null, detail, receipt);
    }
}
