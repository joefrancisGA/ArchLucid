namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-144 per-instance milestone (not execution approval).</summary>
public static class DurableRemediationMilestoneStatus
{
    public const string Unknown = "unknown";

    public const string SourceCorrected = "sourceCorrected";

    public const string Deployed = "deployed";

    public const string Verified = "verified";
}