using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Read-only hook when enabled policy-pack assignments change theory-in-force.</summary>
public interface IConditionalRiskAcceptanceRevalidationPolicyListener
{
    Task NotifyPolicyPinsChangedAsync(ScopeContext scope, CancellationToken cancellationToken = default);
}