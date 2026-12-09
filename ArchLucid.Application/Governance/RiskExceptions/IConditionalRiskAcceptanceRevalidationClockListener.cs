using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

public interface IConditionalRiskAcceptanceRevalidationClockListener
{
    Task NotifyClockCheckpointAsync(ScopeContext scope, CancellationToken cancellationToken = default);
}