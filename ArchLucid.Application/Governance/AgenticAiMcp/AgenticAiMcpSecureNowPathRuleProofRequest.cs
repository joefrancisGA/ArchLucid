namespace ArchLucid.Application.Governance.AgenticAiMcp;

public sealed class AgenticAiMcpSecureNowPathRuleProofRequest
{
    public IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> Findings
    {
        get;
        init;
    } = [];

    /// <summary>Azure Content Safety or similar prompt filter enabled on the AI workload — cannot alone pass path-backed rules.</summary>
    public bool ContentSafetyFilterEnabled
    {
        get;
        init;
    }
}