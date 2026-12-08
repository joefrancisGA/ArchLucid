using System.Text.Json.Serialization;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public sealed class AgenticAiMcpCuratedRulesFileDocument
{
    [JsonPropertyName("pack")]
    public AgenticAiMcpCuratedRulesFilePack? Pack
    {
        get;
        set;
    }

    [JsonPropertyName("rules")]
    public List<AgenticAiMcpCuratedRulesFileRule>? Rules
    {
        get;
        set;
    }
}

public sealed class AgenticAiMcpCuratedRulesFilePack
{
    [JsonPropertyName("frameworkMappingDisclaimer")]
    public string? FrameworkMappingDisclaimer
    {
        get;
        set;
    }

    [JsonPropertyName("description")]
    public string? Description
    {
        get;
        set;
    }

    [JsonPropertyName("version")]
    public string? Version
    {
        get;
        set;
    }
}

public sealed class AgenticAiMcpCuratedRulesFileRule
{
    [JsonPropertyName("id")]
    public string? Id
    {
        get;
        set;
    }

    [JsonPropertyName("title")]
    public string? Title
    {
        get;
        set;
    }

    [JsonPropertyName("severity")]
    public string? Severity
    {
        get;
        set;
    }

    [JsonPropertyName("secureNowPathEvidence")]
    public AgenticAiMcpCuratedRulesFilePathEvidence? SecureNowPathEvidence
    {
        get;
        set;
    }

    [JsonPropertyName("evidenceHints")]
    public List<string>? EvidenceHints
    {
        get;
        set;
    }
}

public sealed class AgenticAiMcpCuratedRulesFilePathEvidence
{
    [JsonPropertyName("operationalFindingMetadataKey")]
    public string? OperationalFindingMetadataKey
    {
        get;
        set;
    }

    [JsonPropertyName("requiresCitedPathId")]
    public bool RequiresCitedPathId
    {
        get;
        set;
    }

    [JsonPropertyName("configurationEvidenceAloneInsufficient")]
    public bool ConfigurationEvidenceAloneInsufficient
    {
        get;
        set;
    }
}