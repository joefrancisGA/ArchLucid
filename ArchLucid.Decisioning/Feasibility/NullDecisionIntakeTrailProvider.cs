using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Decisioning.Feasibility;

/// <inheritdoc cref="IDecisionIntakeTrailProvider" />
public sealed class NullDecisionIntakeTrailProvider : IDecisionIntakeTrailProvider
{
    public static NullDecisionIntakeTrailProvider Instance { get; } = new();

    /// <inheritdoc />
    public Task<TransparencyTrail?> TryGetTransparencyTrailAsync(Guid runId, CancellationToken cancellationToken) =>
        Task.FromResult<TransparencyTrail?>(null);

    /// <inheritdoc />
    public Task<TransparencyTrail?> TryGetTransparencyTrailForLoadedRunAsync(
        ScopeContext scope, RunRecord run, CancellationToken cancellationToken) =>
        Task.FromResult<TransparencyTrail?>(null);
}
