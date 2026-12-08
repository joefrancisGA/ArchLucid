using ArchLucid.Application.Runs;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceCurrentPolicyRevisionResolver(
    IRunPolicyPackPinService runPolicyPackPinService) : IConditionalRiskAcceptanceCurrentPolicyRevisionResolver
{
    public async Task<string?> ResolveAsync(ScopeContext scope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        (_, byte[] hash) = await runPolicyPackPinService.BuildPinAsync(scope, cancellationToken);

        return RunHeaderPinFingerprint.ToHexOrNull(hash);
    }
}