using ArchLucid.Application.Governance.AgenticAiMcp;

namespace ArchLucid.Application.Governance;

public sealed class PolicyPackCoverageProofOptions
{
    public IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> SecureNowPathFindings
    {
        get;
        init;
    } = [];

    public bool ContentSafetyFilterEnabled
    {
        get;
        init;
    }
}