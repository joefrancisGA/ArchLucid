using System.Text.Json;

using ArchLucid.Application.Governance.DefaultPolicyPacks;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Governance.PolicyPacks.CuratedRules;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Loads embedded AI-06 curated rules from the platform-default bundle (FND-191).</summary>
public static class AgenticAiMcpBundledCuratedRulesCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static readonly Lazy<AgenticAiMcpCuratedRulesFileDocument?> Cached = new(LoadBundledOrNull);

    public static AgenticAiMcpCuratedRulesFileDocument? TryGetBundled() => Cached.Value;

    public static AgenticAiMcpCuratedRulesFileDocument LoadBundledOrThrow()
    {
        AgenticAiMcpCuratedRulesFileDocument? document = TryGetBundled();

        if (document is null)
            throw new InvalidOperationException("Bundled AI-06 curated rules could not be loaded.");

        return document;
    }

    private static AgenticAiMcpCuratedRulesFileDocument? LoadBundledOrNull()
    {
        DefaultPolicyPackBundleDefinition? bundle = DefaultPolicyPackBundledManifest.LoadBundles()
            .FirstOrDefault(candidate =>
                string.Equals(candidate.DisplayName, DefaultPolicyPackCatalog.AgenticAiMcpDisplayName, StringComparison.Ordinal));

        if (bundle is null)
            return null;

        PolicyPackContentDocument? content =
            JsonSerializer.Deserialize<PolicyPackContentDocument>(bundle.ContentJson, JsonOptions);

        if (content is null)
            return null;

        if (!PolicyPackContentMetadataReader.TryGetValue(
                content.Metadata,
                PolicyPackCuratedRulesMetadataKey.V1,
                out string? raw)
            || string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return AgenticAiMcpCuratedRulesDocumentLoader.Deserialize(raw);
    }
}