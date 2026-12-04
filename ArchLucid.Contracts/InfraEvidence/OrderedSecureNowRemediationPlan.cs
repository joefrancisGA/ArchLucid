namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Deterministic ordered remediation sequence over ranked SecureNow paths (TB-2410).</summary>
public sealed class OrderedSecureNowRemediationPlan
{
    public string RuleVersion
    {
        get;
        init;
    } = string.Empty;

    public int InitialPathCount
    {
        get;
        init;
    }

    public int FinalRemainingPathCount
    {
        get;
        init;
    }

    public IReadOnlyList<OrderedSecureNowRemediationStep> Steps
    {
        get;
        init;
    } = [];
}