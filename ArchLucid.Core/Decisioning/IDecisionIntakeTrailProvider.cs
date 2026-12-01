using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.Decisioning;

/// <summary>
///     Resolves the Socratic intake <see cref="TransparencyTrail" /> for a run when the request
///     originated from draft intake (ADR 0048 / ADR 0050).
/// </summary>
public interface IDecisionIntakeTrailProvider
{
    Task<TransparencyTrail?> TryGetTransparencyTrailAsync(Guid runId, CancellationToken cancellationToken);

    Task<TransparencyTrail?> TryGetTransparencyTrailForLoadedRunAsync(
        ScopeContext scope, DecisionIntakeRunHeader run, CancellationToken cancellationToken);
}
