namespace ArchLucid.Application.Governance.AgenticAiMcp;

public enum AgenticAiMcpSecureNowPathRuleProofStatus
{
    NotApplicable = 0,
    Proven = 1,
    Unproven = 2,
}

public sealed class AgenticAiMcpSecureNowPathRuleProofResult
{
    public string RuleId
    {
        get;
        init;
    } = string.Empty;

    public AgenticAiMcpSecureNowPathRuleProofStatus Status
    {
        get;
        init;
    }

    public string? Reason
    {
        get;
        init;
    }
}