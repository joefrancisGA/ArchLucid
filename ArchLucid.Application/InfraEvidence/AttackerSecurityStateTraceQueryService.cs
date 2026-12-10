using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

public sealed class AttackerSecurityStateTraceQueryService(ISecurityEvidencePathRepository pathRepository)
    : IAttackerSecurityStateTraceQueryService
{
    private readonly ISecurityEvidencePathRepository _pathRepository =
        pathRepository ?? throw new ArgumentNullException(nameof(pathRepository));

    public async Task<AttackerSecurityStateTraceResponse?> TryGetTraceAsync(
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken = default)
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

        return AttackerSecurityStateTraceProjector.Project(path, hops, projectScope);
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

        return AttackerSecurityStatePathAuthorityGateEvaluator.Evaluate(path, hops, projectScope, maxExpansions);
    }
}