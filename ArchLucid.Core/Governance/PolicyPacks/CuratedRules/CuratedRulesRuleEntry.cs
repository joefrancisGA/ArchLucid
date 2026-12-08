using System.Text.Json.Serialization;

namespace ArchLucid.Core.Governance.PolicyPacks.CuratedRules;

internal sealed class CuratedRulesRuleEntry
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

    [JsonPropertyName("description")]
    public string? Description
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

    [JsonPropertyName("priority")]
    public string? Priority
    {
        get;
        set;
    }

    [JsonPropertyName("remediationGuidance")]
    public string? RemediationGuidance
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

    [JsonPropertyName("frameworkMappings")]
    public List<CuratedRulesFrameworkMappingEntry>? FrameworkMappings
    {
        get;
        set;
    }

    [JsonPropertyName("applicabilityConditions")]
    public CuratedRulesApplicabilityConditions? ApplicabilityConditions
    {
        get;
        set;
    }

    [JsonPropertyName("secureNowPathEvidence")]
    public CuratedRulesSecureNowPathEvidenceSection? SecureNowPathEvidence
    {
        get;
        set;
    }
}
