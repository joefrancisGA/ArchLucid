using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

public sealed class SecurityEvidencePathInspectorQueryService(
    ISecurityEvidencePathRepository pathRepository,
    IProjectScopedOperationalSecurityFindingRepository findingRepository,
    ISecurityEvidenceCutPointRepository cutPointRepository,
    ISecurityEvidencePathRoutingRepository routingRepository,
    ISecurityEvidencePathSearchCoverageRepository searchCoverageRepository,
    AttackerSecurityStateBoundedReachabilityIncrementalContext? boundedReachabilityIncrementalContext = null,
    IAzureInventorySnapshotRepository? inventorySnapshotRepository = null) : ISecurityEvidencePathInspectorQueryService
{
    private readonly AttackerSecurityStateBoundedReachabilityIncrementalContext? _boundedReachabilityIncrementalContext =
        boundedReachabilityIncrementalContext;

    private readonly IAzureInventorySnapshotRepository? _inventorySnapshotRepository = inventorySnapshotRepository;
    public async Task<PagedResponse<SecurityEvidencePathSummaryResponse>> ListPathsAsync(
        ScopeContext scope,
        Guid? snapshotId,
        PathKind? pathKind,
        PathConfidenceBand? confidenceBand,
        Guid? cloudResourceId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        SecurityEvidencePathListFilter filter = new()
        {
            SnapshotId = snapshotId,
            PathKind = pathKind,
            ConfidenceBand = confidenceBand,
            CloudResourceId = cloudResourceId,
        };

        (IReadOnlyList<SecurityEvidencePathRecord> items, int totalCount) = await pathRepository.ListPagedAsync(
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            filter,
            page,
            pageSize,
            cancellationToken);

        IReadOnlyList<SecurityEvidencePathSummaryResponse> summaries = items
            .Select(MapSummary)
            .ToList();

        return PagedResponseBuilder.FromDatabasePage(summaries, totalCount, page, pageSize);
    }

    public async Task<SecurityEvidencePathDetailResponse?> TryGetPathDetailAsync(
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (pathId == Guid.Empty)
        {
            return null;
        }

        SecurityEvidencePathRecord? path = await pathRepository.TryGetByIdInScopeAsync(scope.ToProjectScopeKey(), pathId, cancellationToken);

        if (path is null)
        {
            return null;
        }

        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
            await pathRepository.ListHopsByPathInScopeAsync(scope.ToProjectScopeKey(), pathId, cancellationToken);

        ProjectScopeKey projectScope = scope.ToProjectScopeKey();

        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> findingIdsBySnapshot =
            await findingRepository.ListFindingIdsBySnapshotInScopeAsync(projectScope, path.SnapshotId, cancellationToken);

        IReadOnlyList<Guid> citingFindingIds = await ResolveFindingIdsForPathAsync(
            findingIdsBySnapshot,
            pathId,
            projectScope,
            cancellationToken);

        SecurityEvidencePathHopRecord? weakestHopRecord = hops.FirstOrDefault(hop => hop.HopOrdinal == path.WeakestHopOrdinal);

        IReadOnlyList<SecurityEvidenceCutPointRecord> relatedCutPoints =
            await cutPointRepository.ListByPathIdInScopeAsync(scope.ToProjectScopeKey(), pathId, cancellationToken);

        IReadOnlyList<SecurityEvidencePathRoutingRecord> routingRows =
            await routingRepository.ListByPathIdInScopeAsync(scope.ToProjectScopeKey(), pathId, cancellationToken);

        ProjectSnapshotScopeKey snapshotScope =
            ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), path.SnapshotId);

        IReadOnlyList<SecurityEvidencePathWithHops> fanOutPathsWithHops =
            await pathRepository.ListSharedControlFanOutHopsBySnapshotAsync(snapshotScope, cancellationToken);

        List<SecureNowHypothesisResponse> hypotheses = [];

        hypotheses.AddRange(
            SecureNowHypothesisAnalyzer.AnalyzeDiagnosticHypothesesForPath(path, hops, citingFindingIds));

        // Common-mode analysis only consumes path headers and hops. Fetching citing finding
        // IDs for each fan-out path here caused unnecessary per-path repository lookups
        // whenever the snapshot batch omitted a path; those IDs were never consumed.
        List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> commonModePaths =
            fanOutPathsWithHops.Select(fanOutPath =>
                (fanOutPath.Path, fanOutPath.Hops)).ToList();

        if (!commonModePaths.Any(item => item.Path.PathId == path.PathId))
        {
            commonModePaths.Add((path, hops.Where(hop =>
                    hop.EdgeType.Equals(
                        SecureNowArchitectConstants.SharedControlFanOutHopEdgeType,
                        StringComparison.OrdinalIgnoreCase))
                .ToList()));
        }

        hypotheses.AddRange(
            SecureNowHypothesisAnalyzer
                .AnalyzeCommonModeDependencies(commonModePaths)
                .Where(hypothesis => hypothesis.CitedPathIds.Contains(path.PathId)));

        AttackerSecurityStatePathAuthorityResponse? stateAwarePathAuthority = null;

        if (hops.Count > 0)
        {
            IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> searchCoverageRows =
                await searchCoverageRepository.ListBySnapshotAsync(scope, path.SnapshotId, cancellationToken)
                    .ConfigureAwait(false);

            InventoryPrivilegePathGraphSnapshot? inventoryPrivilegeGraph =
                await AttackerSecurityStateInventoryPrivilegeGraphLoader.TryLoadForSnapshotAsync(
                    _inventorySnapshotRepository,
                    scope,
                    path.SnapshotId,
                    cancellationToken).ConfigureAwait(false);

            stateAwarePathAuthority = AttackerSecurityStatePathAuthorityGateEvaluator.Evaluate(
                path,
                hops,
                projectScope,
                searchCoverageRows: searchCoverageRows,
                incrementalContext: _boundedReachabilityIncrementalContext,
                inventoryPrivilegeGraph: inventoryPrivilegeGraph);
        }

        return new SecurityEvidencePathDetailResponse
        {
            PathId = path.PathId,
            SnapshotId = path.SnapshotId,
            PathKind = path.PathKind.ToString(),
            PathConfidenceBand = path.PathConfidenceBand.ToString(),
            WeakestHopOrdinal = path.WeakestHopOrdinal,
            WeakestHopReason = path.WeakestHopReason,
            CrownJewelAssertionId = path.CrownJewelAssertionId,
            Hops = hops.Select(MapHop).ToList(),
            CitingFindingIds = citingFindingIds,
            WeakestHop = weakestHopRecord is null ? null : MapWeakestHop(weakestHopRecord, path.WeakestHopReason),
            ExplanationTemplate = SecurityEvidencePathExplanationTemplateBuilder.Build(path, hops, relatedCutPoints),
            RelatedCutPoints = relatedCutPoints
                .Select(SecurityEvidenceCutPointResponseMapper.MapSummary)
                .ToList(),
            Routing = routingRows.Select(MapRouting).ToList(),
            Hypotheses = hypotheses,
            StateAwarePathAuthority = stateAwarePathAuthority,
        };
    }

    private async Task<IReadOnlyList<Guid>> ResolveFindingIdsForPathAsync(
        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> findingIdsBySnapshot,
        Guid pathId,
        ProjectScopeKey projectScope,
        CancellationToken cancellationToken)
    {
        if (findingIdsBySnapshot.TryGetValue(pathId, out IReadOnlyList<Guid>? batchedIds))
        {
            return batchedIds;
        }

        return await findingRepository.ListFindingIdsByPathIdInScopeAsync(projectScope, pathId, cancellationToken);
    }

    private static SecurityEvidencePathRoutingResponse MapRouting(SecurityEvidencePathRoutingRecord row) =>
        new()
        {
            Role = row.Role.ToString(),
            PrincipalId = row.PrincipalId,
            DisplayName = row.DisplayName,
            ProvenanceKind = row.ProvenanceKind.ToString(),
            SourceReference = row.SourceReference,
        };

    private static SecurityEvidencePathSummaryResponse MapSummary(SecurityEvidencePathRecord path) =>
        new()
        {
            PathId = path.PathId,
            SnapshotId = path.SnapshotId,
            PathKind = path.PathKind.ToString(),
            PathConfidenceBand = path.PathConfidenceBand.ToString(),
            WeakestHopOrdinal = path.WeakestHopOrdinal,
            WeakestHopReason = path.WeakestHopReason,
            CreatedUtc = path.CreatedUtc,
            UpdatedUtc = path.UpdatedUtc,
        };

    private static SecurityEvidencePathHopResponse MapHop(SecurityEvidencePathHopRecord hop) =>
        new()
        {
            HopOrdinal = hop.HopOrdinal,
            FromNodeLabel = SecurityEvidencePathExplanationTemplateBuilder.ShortNodeLabel(hop.FromNodeId),
            ToNodeLabel = SecurityEvidencePathExplanationTemplateBuilder.ShortNodeLabel(hop.ToNodeId),
            EdgeType = hop.EdgeType,
            ProvenanceKind = hop.ProvenanceKind.ToString(),
            HopConfidenceBand = hop.HopConfidenceBand.ToString(),
            InferenceSource = hop.InferenceSource,
            EvidenceReference = hop.EvidenceReference,
            CloudResourceId = hop.CloudResourceId,
        };

    private static SecurityEvidencePathWeakestHopResponse MapWeakestHop(
        SecurityEvidencePathHopRecord hop,
        string reason) =>
        new()
        {
            HopOrdinal = hop.HopOrdinal,
            EdgeType = hop.EdgeType,
            HopConfidenceBand = hop.HopConfidenceBand.ToString(),
            ProvenanceKind = hop.ProvenanceKind.ToString(),
            Reason = reason,
        };
}
