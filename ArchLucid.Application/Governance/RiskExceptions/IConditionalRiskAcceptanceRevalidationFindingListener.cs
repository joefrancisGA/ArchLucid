using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Read-only hook when finding review state changes; does not mutate waivers.</summary>
public interface IConditionalRiskAcceptanceRevalidationFindingListener
{
    Task NotifyFindingTouchesAsync(
        ScopeContext scope,
        IReadOnlyList<string> touchedFindingIds,
        CancellationToken cancellationToken = default);
}