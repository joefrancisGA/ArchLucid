using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

public sealed class AttackerSecurityStateTraceQueryService(
    ISecurityEvidencePathRepository pathRepository,
    ISecurityEvidencePathSearchCoverageRepository searchCoverageRepository,
    AttackerSecurityStateBoundedReachabilityIncrementalContext? boundedReachabilityIncrementalContext = null,
    IAzureInventorySnapshotRepository? inventorySnapshotRepository = null)
    : IAttackerSecurityStateTraceQueryService
{
    private readonly IAzureInventorySnapshotRepository? _inventorySnapshotRepository = inventorySnapshotRepository;
    private readonly AttackerSecurityStateBoundedReachabilityIncrementalContext? _boundedReachabilityIncrementalContext =
        boundedReachabilityIncrementalContext;
    private readonly ISecurityEvidencePathRepository _pathRepository =
        pathRepository ?? throw new ArgumentNullException(nameof(pathRepository));

    private readonly ISecurityEvidencePathSearchCoverageRepository _searchCoverageRepository =
        searchCoverageRepository ?? throw new ArgumentNullException(nameof(searchCoverageRepository));

    public async Task<AttackerSecurityStateTraceResponse?> TryGetTraceAsync(
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        return await TryBuildTraceAsync(scope, pathId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<AttackerSecurityStateTraceEvaluationResponse?> TryGetTraceEvaluationAsync(
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        AttackerSecurityStateTraceResponse? trace = await TryGetTraceAsync(scope, pathId, cancellationToken)
            .ConfigureAwait(false);

        if (trace is null)
        {
            return null;
        }

        return AttackerSecurityStateTransitionEvaluator.Evaluate(trace);
    }

    public async Task<AttackerSecurityStatePathFeasibilityResponse?> TryGetPathFeasibilityAsync(
        ScopeContext scope,
        Guid pathId,
        string? goalNodeId = null,
        CancellationToken cancellationToken = default)
    {
        AttackerSecurityStateTraceResponse? trace = await TryGetTraceAsync(scope, pathId, cancellationToken)
            .ConfigureAwait(false);

        if (trace is null)
        {
            return null;
        }

        return AttackerSecurityStatePathFeasibilityValidator.Validate(trace, goalNodeId);
    }

    public async Task<AttackerSecurityStateBoundedReachabilityResponse?> TryGetBoundedReachabilityAsync(
        ScopeContext scope,
        Guid pathId,
        string? goalNodeId = null,
        int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions,
        CancellationToken cancellationToken = default)
    {
        AttackerSecurityStateTraceResponse? trace = await TryGetTraceAsync(scope, pathId, cancellationToken)
            .ConfigureAwait(false);

        if (trace is null)
        {
            return null;
        }

        return AttackerSecurityStateBoundedReachabilitySearcher.Search(
            trace,
            goalNodeId,
            maxExpansions,
            _boundedReachabilityIncrementalContext,
            scopeKey: scope.ToProjectScopeKey());
    }

    public async Task<AttackerSecurityStatePathAuthorityResponse?> TryGetPathAuthorityGateAsync(
        ScopeContext scope,
        Guid pathId,
        int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions,
        CancellationToken cancellationToken = default)
    {
        AttackerSecurityStateTraceResponse? trace = await TryBuildTraceAsync(scope, pathId, cancellationToken)
            .ConfigureAwait(false);

        if (trace is null)
        {
            return null;
        }

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(
                trace,
                goalNodeId: null,
                maxExpansions,
                _boundedReachabilityIncrementalContext,
                scopeKey: scope.ToProjectScopeKey());

        return AttackerSecurityStatePathAuthorityGateEvaluator.Map(reachability);
    }

    private async Task<AttackerSecurityStateTraceResponse?> TryBuildTraceAsync(
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (pathId == Guid.Empty)
        {
            return null;
        }

        ProjectScopeKey projectScope = scope.ToProjectScopeKey();
        SecurityEvidencePathRecord? path = await _pathRepository
            .TryGetByIdInScopeAsync(projectScope, pathId, cancellationToken)
            .ConfigureAwait(false);

        if (path is null)
        {
            return null;
        }

        IReadOnlyList<SecurityEvidencePathHopRecord> hops = await _pathRepository
            .ListHopsByPathInScopeAsync(projectScope, pathId, cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> searchCoverage =
            path.SnapshotId == Guid.Empty
                ? []
                : await _searchCoverageRepository
                    .ListBySnapshotAsync(scope, path.SnapshotId, cancellationToken)
                    .ConfigureAwait(false);

        IReadOnlyList<SecurityEvidencePathWithHops>? snapshotSearchPaths = null;

        if (path.SnapshotId != Guid.Empty)
        {
            ProjectSnapshotScopeKey snapshotScope =
                ProjectSnapshotScopeKey.Create(projectScope, path.SnapshotId);

            snapshotSearchPaths =
                await _pathRepository.ListWithHopsBySnapshotAsync(snapshotScope, cancellationToken)
                    .ConfigureAwait(false);
        }

        InventoryPrivilegePathGraphSnapshot? inventoryPrivilegeGraph =
            await AttackerSecurityStateInventoryPrivilegeGraphLoader.TryLoadForSnapshotAsync(
                _inventorySnapshotRepository,
                scope,
                path.SnapshotId,
                cancellationToken).ConfigureAwait(false);

        return AttackerSecurityStateTraceAssembly.Build(
            path,
            hops,
            projectScope,
            searchCoverage,
            snapshotSearchPaths,
            inventoryPrivilegeGraph);
    }
}