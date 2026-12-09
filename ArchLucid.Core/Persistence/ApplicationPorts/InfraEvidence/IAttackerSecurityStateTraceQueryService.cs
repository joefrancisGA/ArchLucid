using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;

public interface IAttackerSecurityStateTraceQueryService
{
    Task<AttackerSecurityStateTraceResponse?> TryGetTraceAsync(
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken = default);

    Task<AttackerSecurityStateTraceEvaluationResponse?> TryGetTraceEvaluationAsync(
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken = default);

    Task<AttackerSecurityStatePathFeasibilityResponse?> TryGetPathFeasibilityAsync(
        ScopeContext scope,
        Guid pathId,
        string? goalNodeId = null,
        CancellationToken cancellationToken = default);

    Task<AttackerSecurityStateBoundedReachabilityResponse?> TryGetBoundedReachabilityAsync(
        ScopeContext scope,
        Guid pathId,
        string? goalNodeId = null,
        int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions,
        CancellationToken cancellationToken = default);

    Task<AttackerSecurityStatePathAuthorityResponse?> TryGetPathAuthorityGateAsync(
        ScopeContext scope,
        Guid pathId,
        int maxExpansions = AttackerSecurityStateBoundedReachabilityResponse.DefaultMaxExpansions,
        CancellationToken cancellationToken = default);
}