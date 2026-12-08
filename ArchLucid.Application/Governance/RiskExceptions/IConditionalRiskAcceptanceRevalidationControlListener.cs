using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

public interface IConditionalRiskAcceptanceRevalidationControlListener
{
    Task NotifyControlTouchesAsync(
        ScopeContext scope,
        IReadOnlyList<string> touchedControlIds,
        CancellationToken cancellationToken = default);
}