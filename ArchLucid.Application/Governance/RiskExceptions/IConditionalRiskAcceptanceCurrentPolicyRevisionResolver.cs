using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Resolves the current project policy-pack pin revision for FND-137 drift checks.</summary>
public interface IConditionalRiskAcceptanceCurrentPolicyRevisionResolver
{
    Task<string?> ResolveAsync(ScopeContext scope, CancellationToken cancellationToken = default);
}