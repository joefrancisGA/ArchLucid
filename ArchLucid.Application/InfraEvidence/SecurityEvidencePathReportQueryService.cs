using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Findings;

using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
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
    AttackerSecurityStateBoundedReachabilityIncrementalContext? boundedReachabilityIncrementalContext = null) : ISecurityEvidencePathReportQueryService
{
    private readonly AttackerSecurityStateBoundedReachabilityIncrementalContext? _boundedReachabilityIncrementalContext =
        boundedReachabilityIncrementalContext;
    private readonly SecureNowCoverageReceiptReader _receiptReader =
        receiptReader ?? new(recoveryJobs, checkpoints, dependencyInputs, coverageArtifact);

    public async Task<SecurityEvidencePathReportResponse?> TryGetReportAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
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

        SecurityEvidencePathReportResponse assembled = SecurityEvidencePathReportAssembler.Assemble(
            snapshotId,
            paths,
            hopEdgeTypes,
            ranks,
            searchCoverage);

        Dictionary<Guid, SecurityEvidencePathRecord> pathsById = paths.ToDictionary(path => path.PathId);
        IReadOnlyList<SecurityEvidencePathWithHops> snapshotSearchPaths =
            await pathRepository.ListWithHopsBySnapshotAsync(snapshotScope, cancellationToken)
                .ConfigureAwait(false);

        InventoryPrivilegePathGraphSnapshot? inventoryPrivilegeGraph =
            await AttackerSecurityStateInventoryPrivilegeGraphLoader.TryLoadForSnapshotAsync(
                snapshotRepository,
                scope,
                snapshotId,
                cancellationToken).ConfigureAwait(false);

        IReadOnlyList<SecurityEvidencePathRankSummaryResponse> vulnerableWithAuthority =
            await SecurityEvidencePathRankSummaryAuthorityEnricher.EnrichAsync(
                scope.ToProjectScopeKey(),
                pathsById,
                assembled.VulnerableAttackPaths,
                pathRepository,
                searchCoverage,
                cancellationToken,
                incrementalContext: _boundedReachabilityIncrementalContext,
                snapshotSearchPaths: snapshotSearchPaths,
                inventoryPrivilegeGraph: inventoryPrivilegeGraph);

        SecurityEvidencePathReportResponse report = new()
        {
            SnapshotId = assembled.SnapshotId,
            VulnerableAttackPaths = vulnerableWithAuthority,
            UnevaluatedGroups = assembled.UnevaluatedGroups,
        };

        AnalysisCoverageSummary coverage = await ReadCoverageAsync(scope, snapshot, report, searchCoverage.Count > 0,
            cancellationToken);
        Guid[] pathIds = report.VulnerableAttackPaths.Select(path => path.PathId).Distinct().ToArray();
        IReadOnlyList<SecurityEvidencePathVerificationRecord> observations = pathIds.Length == 0 ? []
            : await explanationRepository.ListLatestVerificationByPathsAsync(scope, snapshotId, pathIds, cancellationToken);
        HashSet<Guid> allowedPathIds = [.. pathIds];

        return new SecurityEvidencePathReportResponse
        {
            SnapshotId = report.SnapshotId,
            AnalysisCoverage = coverage,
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

    private async Task<AnalysisCoverageSummary> ReadCoverageAsync(ScopeContext scope, AzureInventorySnapshotRecord snapshot,
        SecurityEvidencePathReportResponse report, bool hasSearchLimits, CancellationToken ct)
    {
        var (job, claim, rejection, verified, resourceAnalysisGap, resourceCoverage) = await _receiptReader.ReadAsync(scope, snapshot, ct);

        bool unranked = report.UnevaluatedGroups.Any(group =>
            group.ReasonCode == SecurityEvidencePathReportReasonCodes.VulnerablePathsUnranked);
        return SecureNowPathAnalysisCoverage.Evaluate(snapshot, job, claim, rejection, verified, hasSearchLimits,
            report.UnevaluatedGroups.Any(group => group.PathIds.Count > 0 &&
                group.ReasonCode != SecurityEvidencePathReportReasonCodes.VulnerablePathsUnranked), unranked, (clock ?? TimeProvider.System).UtcNowDateTime(),
            executionOptions?.CurrentValue.SecureNowReuseMaxAgeHours ?? 24, resourceAnalysisGap, resourceCoverage);
    }

    private static bool BelongsToSnapshot(SecurityEvidencePathVerificationRecord row, ScopeContext scope, Guid snapshotId) =>
        row.Verification.IsValidForScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId, snapshotId);
}
