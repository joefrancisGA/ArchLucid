using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Application.InfraEvidence.SecureNowPolicy;

/// <summary>Matches Azure Policy selectors using only the observed resource type and location.</summary>
internal static class AzurePolicyBaselineResourceSelectors
{
    internal static bool? Match(JsonElement properties, AzureExtractorExtendedResourceRow? resource)
    {
        JsonElement groups = AzurePolicyBaselineEvidence.Property(properties, "resourceSelectors");
        if (groups.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
            || (groups.ValueKind == JsonValueKind.Array && groups.GetArrayLength() == 0))
            return true;
        if (groups.ValueKind != JsonValueKind.Array)
            return null;

        // Any selector group can apply, but all selectors within that group must match.
        bool? result = false;
        foreach (JsonElement group in groups.EnumerateArray())
        {
            JsonElement selectors = AzurePolicyBaselineEvidence.Property(group, "selectors");
            if (selectors.ValueKind != JsonValueKind.Array || selectors.GetArrayLength() == 0)
            {
                result = null;
                continue;
            }

            bool? match = true;
            foreach (JsonElement selector in selectors.EnumerateArray())
                match &= MatchSelector(selector, resource);
            if (match == true)
                return true;
            result |= match;
        }
        return result;
    }

    private static bool? MatchSelector(JsonElement selector, AzureExtractorExtendedResourceRow? resource)
    {
        string? value = AzurePolicyBaselineEvidence.Text(selector, "kind")?.ToUpperInvariant() switch
        {
            "RESOURCELOCATION" => resource?.Location,
            "RESOURCETYPE" => resource?.ResourceType,
            // No subscription-level locationless resources or request principals in this evidence path.
            _ => null,
        };
        if (string.IsNullOrWhiteSpace(value))
            return null;

        JsonElement include = AzurePolicyBaselineEvidence.Property(selector, "in");
        JsonElement exclude = AzurePolicyBaselineEvidence.Property(selector, "notIn");
        if ((include.ValueKind == JsonValueKind.Undefined) == (exclude.ValueKind == JsonValueKind.Undefined))
            return null;

        bool allowList = include.ValueKind != JsonValueKind.Undefined;
        JsonElement choices = allowList ? include : exclude;
        if (choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0)
            return null;

        bool matched = false;
        foreach (JsonElement choice in choices.EnumerateArray())
        {
            if (choice.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(choice.GetString()))
                return null;
            matched |= string.Equals(value.Trim(), choice.GetString()!.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        return allowList ? matched : !matched;
    }
}
