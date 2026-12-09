namespace ArchLucid.Contracts.Architecture;

/// <summary>Property-level causal verification outcome (FND-142 slice 3). Not interchangeable with cause attribution status.</summary>
public static class SystemicRootCauseCausalVerificationStatus
{
    public const string Verified = "verified";

    public const string Refuted = "refuted";

    public const string Inconclusive = "inconclusive";
}