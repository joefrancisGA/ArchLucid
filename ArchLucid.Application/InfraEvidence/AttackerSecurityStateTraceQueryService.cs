using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

public sealed class AttackerSecurityStateTraceQueryService(
    ISecurityEvidencePathRepository pathRepository,
    ISecurityEvidencePathSearchCoverageRepository searchCoverageRepository)
    : IAttackerSecurityStateTraceQueryService
{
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

        return AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId, maxExpansions);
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
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, goalNodeId: null, maxExpansions);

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

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceProjector.Project(path, hops, projectScope);

        await ApplySnapshotSearchCoverageGapAsync(scope, path.SnapshotId, trace, cancellationToken)
            .ConfigureAwait(false);

        return trace;
    }

    private async Task ApplySnapshotSearchCoverageGapAsync(
        ScopeContext scope,
        Guid snapshotId,
        AttackerSecurityStateTraceResponse trace,
        CancellationToken cancellationToken)
    {
        if (snapshotId == Guid.Empty)
        {
            return;
        }

        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> rows = await _searchCoverageRepository
            .ListBySnapshotAsync(scope, snapshotId, cancellationToken)
            .ConfigureAwait(false);

        if (!AttackerSecurityStateSnapshotSearchCoverage.IndicatesIncompleteLocalView(rows))
        {
            return;
        }

        if (trace.TraceGaps.Any(static gap =>
                string.Equals(gap, AttackerSecurityStateTraceGapCodes.IncompleteLocalView, StringComparison.Ordinal)))
        {
            return;
        }

        trace.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.IncompleteLocalView);
    }
}