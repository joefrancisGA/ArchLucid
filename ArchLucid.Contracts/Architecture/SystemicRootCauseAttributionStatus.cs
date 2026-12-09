namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-142 causal attribution lifecycle (correlation alone is never <see cref="Confirmed" />).</summary>
public static class SystemicRootCauseAttributionStatus
{
    public const string Candidate = "candidate";
    public const string Confirmed = "confirmed";
    public const string Refuted = "refuted";
    public const string Inconclusive = "inconclusive";
}