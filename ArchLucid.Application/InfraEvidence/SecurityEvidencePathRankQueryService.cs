using System.Text.Json;

using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

public sealed class SecurityEvidencePathRankQueryService(
    ISecurityEvidencePathRepository pathRepository,
    ISecurityEvidencePathRankRepository rankRepository,
    ISecurityEvidenceCutPointRepository cutPointRepository,
    IProjectScopedOperationalSecurityFindingRepository findingRepository,
    ISecurityEvidencePathSearchCoverageRepository searchCoverageRepository,
    AttackerSecurityStateBoundedReachabilityIncrementalContext? boundedReachabilityIncrementalContext = null,
    IAzureInventorySnapshotRepository? inventorySnapshotRepository = null) : ISecurityEvidencePathRankQueryService
{
    private readonly IAzureInventorySnapshotRepository? _inventorySnapshotRepository = inventorySnapshotRepository;

    private readonly AttackerSecurityStateBoundedReachabilityIncrementalContext? _boundedReachabilityIncrementalContext =
        boundedReachabilityIncrementalContext;
    public async Task<SecurityEvidencePathRankedPageResponse> ListRankedPathsAsync(
        ScopeContext scope,
        Guid? snapshotId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        // ASP.NET binds an omitted snapshot filter as null and `0000...` as Guid.Empty.
        // Cut-point loading below already treats empty as unset; ranks must match or the
        // inspector returns no paths for the same request.

        if (snapshotId == Guid.Empty)
        {
            snapshotId = null;
        }

        (page, pageSize) = PaginationDefaults.Normalize(page, pageSize);

        (IReadOnlyList<SecurityEvidencePathRankRecord> ranks, int totalCount) =
            await rankRepository.ListRankedPagedAsync(
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                snapshotId,
                page,
                pageSize,
                cancellationToken);

        IReadOnlyList<SecurityEvidenceCutPointRecord> topCutPoints = [];

        if (snapshotId is not null && snapshotId != Guid.Empty)
        {
            topCutPoints = (await cutPointRepository.ListBySnapshotAsync(
                ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), snapshotId.Value),
                cancellationToken)).Where(cutPoint => cutPoint.SnapshotId == snapshotId.Value).ToList();
        }

        if (ranks.Count == 0)
        {
            return new SecurityEvidencePathRankedPageResponse
            {
                Items = [],
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TopCutPoints = topCutPoints
                    .Take(10)
                    .Select(SecurityEvidenceCutPointResponseMapper.MapSummary)
                    .ToList(),
            };
        }

        ProjectScopeKey projectScope = scope.ToProjectScopeKey();
        Guid[] pathIds = ranks.Select(rank => rank.PathId).Distinct().ToArray();

        IReadOnlyList<SecurityEvidencePathRecord> loadedPaths =
            await pathRepository.ListByIdsInScopeAsync(projectScope, pathIds, cancellationToken);

        // Match by both path and snapshot. A set avoids scanning every rank
        // for every loaded header, while preserving cross-snapshot rejection.
        HashSet<(Guid PathId, Guid SnapshotId)> rankedKeys = ranks
            .Where(rank => snapshotId is null || snapshotId == rank.SnapshotId)
            .Select(rank => (rank.PathId, rank.SnapshotId))
            .ToHashSet();

        Dictionary<(Guid PathId, Guid SnapshotId), SecurityEvidencePathRecord> pathHeaders = loadedPaths
            .Where(path => rankedKeys.Contains((path.PathId, path.SnapshotId)))
            .GroupBy(path => (path.PathId, path.SnapshotId))
            .ToDictionary(group => group.Key, group => group.First());

        IReadOnlyList<SecurityEvidenceCutPointRecord> cutPointPool = snapshotId is not null && snapshotId != Guid.Empty
            ? topCutPoints
            : await cutPointRepository.ListBySnapshotsInScopeAsync(
                projectScope,
                ranks.Select(rank => rank.SnapshotId).Distinct().ToArray(),
                cancellationToken);

        // Deserialize each cut-point path list only once per page and index
        // by (snapshot, path). The previous loop parsed every JSON list again
        // for every ranked path, producing O(paths * cutPoints) work.
        Dictionary<(Guid SnapshotId, Guid PathId), List<SecurityEvidenceCutPointRecord>> cutPointsByPath = [];

        foreach (SecurityEvidenceCutPointRecord cutPoint in cutPointPool)
        {
            foreach (Guid citedPathId in GetCitedPathIds(cutPoint))
            {
                (Guid SnapshotId, Guid PathId) key = (cutPoint.SnapshotId, citedPathId);

                if (!cutPointsByPath.TryGetValue(key, out List<SecurityEvidenceCutPointRecord>? matches))
                {
                    matches = [];
                    cutPointsByPath[key] = matches;
                }

                matches.Add(cutPoint);
            }
        }

        List<(Guid PathId, Guid SnapshotId)> rankedPathKeys = ranks
            .Select(rank => (rank.PathId, rank.SnapshotId))
            .ToList();

        HashSet<Guid> aiAgentExposurePathIds = await OperationalSecurityPathAiAgentExposureResolver.ResolvePathIdsAsync(
            projectScope,
            rankedPathKeys,
            findingRepository,
            cancellationToken);

        HashSet<Guid> retrievalWriteExposurePathIds =
            await OperationalSecurityPathAiRetrievalStoreWriteExposureResolver.ResolvePathIdsAsync(
                projectScope,
                rankedPathKeys,
                findingRepository,
                cancellationToken);

        HashSet<Guid> aiEgressExposurePathIds = await OperationalSecurityPathAiEgressExposureResolver.ResolvePathIdsAsync(
            projectScope,
            rankedPathKeys,
            findingRepository,
            cancellationToken);

        HashSet<Guid> aiDeclaredInfluenceExposurePathIds =
            await OperationalSecurityPathAiDeclaredInfluenceExposureResolver.ResolvePathIdsAsync(
                projectScope,
                rankedPathKeys,
                findingRepository,
                cancellationToken);

        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> searchCoverageRows = [];

        IReadOnlyList<SecurityEvidencePathWithHops>? snapshotSearchPaths = null;

        if (snapshotId is not null && snapshotId != Guid.Empty)
        {
            searchCoverageRows = await searchCoverageRepository
                .ListBySnapshotAsync(scope, snapshotId.Value, cancellationToken)
                .ConfigureAwait(false);

            ProjectSnapshotScopeKey snapshotScope =
                ProjectSnapshotScopeKey.Create(projectScope, snapshotId.Value);

            snapshotSearchPaths =
                await pathRepository.ListWithHopsBySnapshotAsync(snapshotScope, cancellationToken)
                    .ConfigureAwait(false);
        }

        InventoryPrivilegePathGraphSnapshot? inventoryPrivilegeGraph =
            snapshotId is not null && snapshotId != Guid.Empty
                ? await AttackerSecurityStateInventoryPrivilegeGraphLoader.TryLoadForSnapshotAsync(
                    _inventorySnapshotRepository,
                    scope,
                    snapshotId.Value,
                    cancellationToken).ConfigureAwait(false)
                : null;

        List<SecurityEvidencePathRankSummaryResponse> summaries = [];

        foreach (SecurityEvidencePathRankRecord rank in ranks)
        {
            if (!pathHeaders.TryGetValue((rank.PathId, rank.SnapshotId), out SecurityEvidencePathRecord? path))
            {
                continue;
            }

            cutPointsByPath.TryGetValue((path.SnapshotId, path.PathId), out List<SecurityEvidenceCutPointRecord>? relatedCutPoints);

            IReadOnlyList<SecurityEvidencePathHopRecord> hops =
                await pathRepository.ListHopsByPathInScopeAsync(projectScope, path.PathId, cancellationToken);

            AttackerSecurityStatePathAuthorityResponse? stateAwarePathAuthority =
                AttackerSecurityStatePathAuthorityResolver.TryResolveForPath(
                    path,
                    hops,
                    projectScope,
                    searchCoverageRows,
                    incrementalContext: _boundedReachabilityIncrementalContext,
                    snapshotSearchPaths: snapshotSearchPaths,
                    inventoryPrivilegeGraph: inventoryPrivilegeGraph);

            summaries.Add(MapSummary(
                rank,
                path,
                relatedCutPoints ?? [],
                aiAgentExposurePathIds.Contains(rank.PathId),
                retrievalWriteExposurePathIds.Contains(rank.PathId),
                aiEgressExposurePathIds.Contains(rank.PathId),
                aiDeclaredInfluenceExposurePathIds.Contains(rank.PathId),
                stateAwarePathAuthority));
        }

        return new SecurityEvidencePathRankedPageResponse
        {
            Items = summaries,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TopCutPoints = topCutPoints
                .Take(10)
                .Select(SecurityEvidenceCutPointResponseMapper.MapSummary)
                .ToList(),
        };
    }

    public async Task<SecurityEvidencePathRankDetailResponse?> TryGetPathRankAsync(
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

        SecurityEvidencePathRankRecord? rank =
            await rankRepository.TryGetRankInScopeAsync(scope.ToProjectScopeKey(), pathId, cancellationToken);

        if (rank is null || rank.PathId != path.PathId || rank.SnapshotId != path.SnapshotId)
        {
            return null;
        }

        SecurityEvidencePathRankProse prose =
            SecurityEvidencePathRankExplanationBuilder.BuildDimensionProse(path, rank);

        IReadOnlyList<SecurityEvidencePathRankRecord> snapshotRanks =
            await rankRepository.ListBySnapshotAsync(
                ProjectSnapshotScopeKey.Create(scope.ToProjectScopeKey(), path.SnapshotId),
                cancellationToken);
        string nextStoredPathRankContext =
            SecurityEvidencePathRankContextBuilder.BuildNextStoredPathRankContext(path.PathId, snapshotRanks);

        ProjectScopeKey projectScope = scope.ToProjectScopeKey();
        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
            await pathRepository.ListHopsByPathInScopeAsync(projectScope, path.PathId, cancellationToken);

        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> searchCoverageRows =
            await searchCoverageRepository.ListBySnapshotAsync(scope, path.SnapshotId, cancellationToken)
                .ConfigureAwait(false);

        IReadOnlyList<SecurityEvidencePathWithHops>? snapshotSearchPaths = null;

        if (path.SnapshotId != Guid.Empty)
        {
            ProjectSnapshotScopeKey snapshotScope =
                ProjectSnapshotScopeKey.Create(projectScope, path.SnapshotId);

            snapshotSearchPaths =
                await pathRepository.ListWithHopsBySnapshotAsync(snapshotScope, cancellationToken)
                    .ConfigureAwait(false);
        }

        InventoryPrivilegePathGraphSnapshot? inventoryPrivilegeGraph =
            await AttackerSecurityStateInventoryPrivilegeGraphLoader.TryLoadForSnapshotAsync(
                _inventorySnapshotRepository,
                scope,
                path.SnapshotId,
                cancellationToken).ConfigureAwait(false);

        AttackerSecurityStatePathAuthorityResponse? stateAwarePathAuthority =
            AttackerSecurityStatePathAuthorityResolver.TryResolveForPath(
                path,
                hops,
                projectScope,
                searchCoverageRows,
                incrementalContext: _boundedReachabilityIncrementalContext,
                snapshotSearchPaths: snapshotSearchPaths,
                inventoryPrivilegeGraph: inventoryPrivilegeGraph);

        return new SecurityEvidencePathRankDetailResponse
        {
            PathId = rank.PathId,
            SnapshotId = rank.SnapshotId,
            RankOrder = rank.RankOrder,
            RuleVersion = rank.RuleVersion,
            TechnicalExposureScore = rank.TechnicalExposureScore,
            PrivilegeDepthScore = rank.PrivilegeDepthScore,
            BlastRadiusScore = rank.BlastRadiusScore,
            BusinessConsequenceScore = rank.BusinessConsequenceScore,
            ConfidenceBandScore = rank.ConfidenceBandScore,
            CompositeSortScore = rank.CompositeSortScore,
            ExplanationSummary = rank.ExplanationSummary,
            BreakdownJson = rank.BreakdownJson,
            PathKind = path.PathKind.ToString(),
            PathConfidenceBand = path.PathConfidenceBand.ToString(),
            DimensionProse = new SecurityEvidencePathRankDimensionProseResponse
            {
                TechnicalExposure = prose.TechnicalExposure,
                PrivilegeDepth = prose.PrivilegeDepth,
                BlastRadius = prose.BlastRadius,
                BusinessConsequence = prose.BusinessConsequence,
                ConfidenceBand = prose.ConfidenceBand,
                Overall = prose.Overall,
            },
            ComputedUtc = rank.ComputedUtc,
            NextStoredPathRankContext = nextStoredPathRankContext,
            StateAwarePathAuthority = stateAwarePathAuthority,
        };
    }

    private static IReadOnlyCollection<Guid> GetCitedPathIds(SecurityEvidenceCutPointRecord cutPoint)
    {
        if (string.IsNullOrWhiteSpace(cutPoint.CollapsedPathIdsJson))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(cutPoint.CollapsedPathIdsJson)?
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToArray() ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static SecurityEvidencePathRankSummaryResponse MapSummary(
        SecurityEvidencePathRankRecord rank,
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidenceCutPointRecord> relatedCutPoints,
        bool aiAgentExposure,
        bool aiRetrievalStoreWriteExposure,
        bool aiEgressExposure,
        bool aiDeclaredInfluenceExposure,
        AttackerSecurityStatePathAuthorityResponse? stateAwarePathAuthority) =>
        new()
        {
            PathId = rank.PathId,
            SnapshotId = rank.SnapshotId,
            RankOrder = rank.RankOrder,
            RuleVersion = rank.RuleVersion,
            TechnicalExposureScore = rank.TechnicalExposureScore,
            PrivilegeDepthScore = rank.PrivilegeDepthScore,
            BlastRadiusScore = rank.BlastRadiusScore,
            BusinessConsequenceScore = rank.BusinessConsequenceScore,
            ConfidenceBandScore = rank.ConfidenceBandScore,
            CompositeSortScore = rank.CompositeSortScore,
            ExplanationSummary = rank.ExplanationSummary,
            PathKind = path.PathKind.ToString(),
            PathConfidenceBand = path.PathConfidenceBand.ToString(),
            ComputedUtc = rank.ComputedUtc,
            RelatedCutPoints = relatedCutPoints
                .Select(SecurityEvidenceCutPointResponseMapper.MapSummary)
                .ToList(),
            AiAgentExposure = aiAgentExposure,
            AiRetrievalStoreWriteExposure = aiRetrievalStoreWriteExposure,
            AiEgressExposure = aiEgressExposure,
            AiDeclaredInfluenceExposure = aiDeclaredInfluenceExposure,
            StateAwarePathAuthority = stateAwarePathAuthority,
        };
}
