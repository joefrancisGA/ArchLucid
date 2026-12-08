namespace ArchLucid.Contracts.Governance.PolicyPacks;

public sealed class AgenticAiMcpRunRuleProofStatusRow
{
    public string RuleId
    {
        get;
        init;
    } = string.Empty;

    /// <summary>Proven or Unproven for assigned rules on this run.</summary>
    public string ProofStatus
    {
        get;
        init;
    } = string.Empty;

    public string? Reason
    {
        get;
        init;
    }
}