using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Contracts.Findings;

using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.InfraEvidence;

public sealed class SecurityEvidencePathReportQueryService(
    IAzureInventorySnapshotRepository snapshotRepository,
    ISecurityEvidencePathRepository pathRepository,
    ISecurityEvidencePathRankRepository rankRepository,
    ISecurityEvidencePathSearchCoverageRepository searchCoverageRepository,
    ISecurityEvidencePathExplanationRepository explanationRepository,
    ISecureNowAnalysisRecoveryJobs? recoveryJobs = null,
    IAnalysisRecoveryRepository? checkpoints = null,
    SecureNowDependencyInputs? dependencyInputs = null,
    IOptionsMonitor<AnalysisStageExecutionOptions>? executionOptions = null,
    TimeProvider? clock = null,
    SecureNowResourceCoverageArtifact? coverageArtifact = null,
    SecureNowCoverageReceiptReader? receiptReader = null,
    EvidenceContradictionWorkflow? contradictionWorkflow = null) : ISecurityEvidencePathReportQueryService
{
    private readonly SecureNowCoverageReceiptReader _receiptReader =
        receiptReader ?? new(recoveryJobs, checkpoints, dependencyInputs, coverageArtifact);

    public Task<SecurityEvidencePathReportResponse?> TryGetReportAsync(
        ScopeContext scope, Guid snapshotId, CancellationToken cancellationToken = default) =>
        ReadReportAsync(scope, snapshotId, reviewerMayReadEngineeringCases: false, cancellationToken);

    public Task<SecurityEvidencePathReportResponse?> TryGetReportForEngineeringReviewerAsync(
        ScopeContext scope, Guid snapshotId, CancellationToken cancellationToken = default) =>
        ReadReportAsync(scope, snapshotId, reviewerMayReadEngineeringCases: true, cancellationToken);

    private async Task<SecurityEvidencePathReportResponse?> ReadReportAsync(
        ScopeContext scope, Guid snapshotId, bool reviewerMayReadEngineeringCases, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (snapshotId == Guid.Empty)
        {
            return null;
        }

        AzureInventorySnapshotRecord? snapshot =
            await snapshotRepository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

        if (snapshot is null || snapshot.SnapshotId != snapshotId || snapshot.TenantId != scope.TenantId ||
            snapshot.WorkspaceId != scope.WorkspaceId || snapshot.ProjectId != scope.ProjectId)
        {
            return null;
        }

        ProjectSnapshotScopeKey snapshotScope = ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), snapshotId);

        IReadOnlyList<SecurityEvidencePathRecord> paths =
            await pathRepository.ListBySnapshotAsync(snapshotScope, cancellationToken);

        IReadOnlyList<SecurityEvidencePathHopEdgeTypeReadModel> hopEdgeTypes =
            await pathRepository.ListHopEdgeTypesBySnapshotAsync(snapshotScope, cancellationToken);

        IReadOnlyList<SecurityEvidencePathRankRecord> ranks =
            await rankRepository.ListBySnapshotAsync(snapshotScope, cancellationToken);

        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> searchCoverage =
            await searchCoverageRepository.ListBySnapshotAsync(scope, snapshotId, cancellationToken);

        SecurityEvidencePathReportResponse report = SecurityEvidencePathReportAssembler.Assemble(
            snapshotId,
            paths,
            hopEdgeTypes,
            ranks,
            searchCoverage);

        var (coverage, receipt) = await ReadCoverageAsync(scope, snapshot, report, searchCoverage.Count > 0, cancellationToken);
        var contradiction = await ReadContradictionAsync(snapshotScope, receipt, reviewerMayReadEngineeringCases, cancellationToken);
        Guid[] pathIds = report.VulnerableAttackPaths.Select(path => path.PathId).Distinct().ToArray();
        IReadOnlyList<SecurityEvidencePathVerificationRecord> observations = pathIds.Length == 0 ? []
            : await explanationRepository.ListLatestVerificationByPathsAsync(scope, snapshotId, pathIds, cancellationToken);
        HashSet<Guid> allowedPathIds = [.. pathIds];

        return new SecurityEvidencePathReportResponse
        {
            SnapshotId = report.SnapshotId,
            AnalysisCoverage = coverage,
            ContradictionReview = contradiction,
            VulnerableAttackPaths = report.VulnerableAttackPaths,
            UnevaluatedGroups = report.UnevaluatedGroups,
            InventoryVerifications = observations
                .Where(row => allowedPathIds.Contains(row.PathId) && BelongsToSnapshot(row, scope, snapshotId))
                .OrderBy(row => row.PathId)
                .Select(row => new SecurityEvidencePathReportVerificationResponse(
                    row.PathId, row.ExplanationId, row.RecordedUtc, row.Verification)
                {
                    VerificationProvenance = InventoryVerificationProvenanceProjection.FromProbe(scope,
                        VerificationSubjectKind.SecurityEvidencePath, row.PathId.ToString("D"), snapshotId,
                        snapshotId, row.Verification, row.RecordedUtc),
                }).ToList(),
        };
    }

    private async Task<(AnalysisCoverageSummary Coverage, SecureNowDependencyReceipt? VerifiedReceipt)> ReadCoverageAsync(
        ScopeContext scope, AzureInventorySnapshotRecord snapshot, SecurityEvidencePathReportResponse report,
        bool hasSearchLimits, CancellationToken ct)
    {
        var (job, claim, rejection, verified, resourceAnalysisGap, resourceCoverage, verifiedReceipt) =
            await _receiptReader.ReadAsync(scope, snapshot, ct);

        bool unranked = report.UnevaluatedGroups.Any(group =>
            group.ReasonCode == SecurityEvidencePathReportReasonCodes.VulnerablePathsUnranked);
        var coverage = SecureNowPathAnalysisCoverage.Evaluate(snapshot, job, claim, rejection, verified, hasSearchLimits,
            report.UnevaluatedGroups.Any(group => group.PathIds.Count > 0 &&
                group.ReasonCode != SecurityEvidencePathReportReasonCodes.VulnerablePathsUnranked), unranked, (clock ?? TimeProvider.System).UtcNowDateTime(),
            executionOptions?.CurrentValue.SecureNowReuseMaxAgeHours ?? 24, resourceAnalysisGap, resourceCoverage);
        return (coverage, verifiedReceipt);
    }

    private async Task<SecurityEvidencePathReportContradiction?> ReadContradictionAsync(
        ProjectSnapshotScopeKey scope, SecureNowDependencyReceipt? receipt, bool reviewerMayReadEngineeringCases,
        CancellationToken ct)
    {
        if (contradictionWorkflow is null || receipt?.ContradictionReview is not { } reference)
            return null;

        // The reference and the inventory fingerprint both come from the verified server checkpoint.
        var pin = new EvidenceContradictionReporter.EvidencePin(new ResourceAnalysisCoverage.Binding(scope, receipt.Evidence),
            reference.AssessmentId, reference.EvidenceArtifactId);
        var review = await contradictionWorkflow.ReadRetainedReviewForProductAsync(pin, reference.Digest, "securenow",
            reviewerMayReadEngineeringCases, ct);
        if (review is null)
            return null;

        var observations = review.Observations.Select(row => new SecurityEvidencePathReportContradictionObservation(
            row.Value, row.Source, row.Provenance.ToString(), row.EvidenceReference,
            row.ObservedAt, row.AppliesFrom, row.AppliesUntil)).ToArray();
        string? caseLink = reviewerMayReadEngineeringCases && review.ReviewCaseId is Guid caseId
            ? $"/v1/internal/engineering/coverage-gaps/{caseId:D}/impacts" : null;
        return new(review.AssessmentId, review.EvidenceArtifactId, review.ResourceId, review.Status, observations, caseLink);
    }

    private static bool BelongsToSnapshot(SecurityEvidencePathVerificationRecord row, ScopeContext scope, Guid snapshotId) =>
        row.Verification.IsValidForScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId, snapshotId);
}
