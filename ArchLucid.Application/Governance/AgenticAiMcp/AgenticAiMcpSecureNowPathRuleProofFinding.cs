namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Minimal operational finding surface for AI-06 path-backed rule proof (FND-191).</summary>
public sealed class AgenticAiMcpSecureNowPathRuleProofFinding
{
    public Guid? PathId
    {
        get;
        init;
    }

    public string? PolicyRuleId
    {
        get;
        init;
    }

    public IReadOnlyDictionary<string, string> Metadata
    {
        get;
        init;
    } = new Dictionary<string, string>(StringComparer.Ordinal);
}