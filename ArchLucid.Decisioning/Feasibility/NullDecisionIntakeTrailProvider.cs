using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Decisioning;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Decisioning.Feasibility;

/// <inheritdoc cref="IDecisionIntakeTrailProvider" />
public sealed class NullDecisionIntakeTrailProvider : IDecisionIntakeTrailProvider
{
    public static NullDecisionIntakeTrailProvider Instance { get; } = new();

    public Task<TransparencyTrail?> TryGetTransparencyTrailAsync(Guid runId, CancellationToken cancellationToken) =>
        Task.FromResult<TransparencyTrail?>(null);

    public Task<TransparencyTrail?> TryGetTransparencyTrailForLoadedRunAsync(
        ScopeContext scope, DecisionIntakeRunHeader run, CancellationToken cancellationToken) =>
        Task.FromResult<TransparencyTrail?>(null);
}
