namespace ArchLucid.Contracts.Governance;

/// <summary>One assigned AI-06 rule that lacked SecureNow path or GPI proof at pre-finalize.</summary>
public sealed class PolicyPackCoverageProofUnprovenAgentRuleRow
{
    public string RuleId
    {
        get;
        init;
    } = null!;

    /// <summary>Operator-facing proof channel label (e.g. SecureNow path, GPI manifest).</summary>
    public string ProofKind
    {
        get;
        init;
    } = null!;

    public string? Reason
    {
        get;
        init;
    }
}