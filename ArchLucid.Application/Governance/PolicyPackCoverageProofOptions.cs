using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Governance;

public sealed class PolicyPackCoverageProofOptions
{
    public GoldenManifest? ExecuteGoldenManifest
    {
        get;
        init;
    }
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