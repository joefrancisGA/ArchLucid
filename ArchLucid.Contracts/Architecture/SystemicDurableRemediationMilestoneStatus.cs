namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-144 per-instance milestone rollup (read-only; not execution authorization).</summary>
public static class SystemicDurableRemediationMilestoneStatus
{
    public const string Unknown = "unknown";

    public const string SourceCorrected = "sourceCorrected";

    public const string Deployed = "deployed";

    public const string Verified = "verified";
}