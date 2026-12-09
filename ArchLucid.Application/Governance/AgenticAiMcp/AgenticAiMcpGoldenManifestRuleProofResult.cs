namespace ArchLucid.Application.Governance.AgenticAiMcp;

public sealed class AgenticAiMcpGoldenManifestRuleProofResult
{
    public required string RuleId
    {
        get;
        init;
    }

    public AgenticAiMcpGoldenManifestRuleProofStatus Status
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