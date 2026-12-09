using System.Text.Json.Serialization;

namespace ArchLucid.Core.Governance.PolicyPacks.CuratedRules;

/// <summary>
///     Curated rule extension (FND-191): pass requires cited SecureNow operational finding metadata and optional PathId.
/// </summary>
public sealed class CuratedRulesSecureNowPathEvidenceSection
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

    /// <summary>When true, inventory/config hints (e.g. content safety enabled) cannot satisfy the rule alone.</summary>
    [JsonPropertyName("configurationEvidenceAloneInsufficient")]
    public bool ConfigurationEvidenceAloneInsufficient
    {
        get;
        set;
    }
}