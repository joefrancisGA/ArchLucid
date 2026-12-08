namespace ArchLucid.Application.Governance;

/// <summary>Per-request deduplication of policy-pin selection when the resolved pin hash is unchanged.</summary>
public sealed class ConditionalRiskAcceptanceRevalidationPolicyPinState
{
    public bool TryMarkChanged(string? currentRevision)
    {
        if (string.Equals(LastResolvedRevision, currentRevision, StringComparison.Ordinal))
            return false;

        LastResolvedRevision = currentRevision;
        return true;
    }

    public string? LastResolvedRevision { get; private set; }
}