using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

internal static class InventoryFloorFlattenedKeyFixtureVerifier
{
    public static void AssertFixtureSatisfiesManifest(string manifestFilename, string fixtureFilename)
    {
        string manifestJson = InventoryFloorAssuranceFixtureReader.ReadText("inventory-floor", manifestFilename);
        AzureInventoryFlattenedKeyManifest manifest = AzureInventoryFlattenedKeyManifest.Parse(manifestJson);

        using JsonDocument fixture = InventoryFloorAssuranceFixtureReader.ReadJson("inventory-floor", fixtureFilename);
        JsonElement resource = fixture.RootElement;
        string resourceType = resource.GetProperty("type").GetString()!;
        JsonElement propertiesElement = resource.GetProperty("properties");
        string forensicJson = resource.GetRawText();

        Dictionary<string, object?> expanded = HostedAzureInventoryResourcePropertyExpander.Expand(
            resourceType,
            propertiesElement,
            []);

        Dictionary<string, string> flattened = ToStringProperties(expanded);
        AzureInventoryForensicArmPropertyAutoFlattener.MergeFromForensicDocument(
            flattened,
            resourceType,
            forensicJson);

        foreach (AzureInventoryFlattenedKeyManifestEntry entry in manifest.Entries)
        {
            if (!entry.ResourceType.Equals(resourceType, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            IReadOnlyList<string> missing =
                AzureInventoryFlattenedKeyManifest.FindMissingPromisedKeys(entry, flattened);

            missing.Should().BeEmpty(
                $"[{manifest.Family}] missing promised keys for {resourceType}: {string.Join(", ", missing)}");
        }
    }

    private static Dictionary<string, string> ToStringProperties(IReadOnlyDictionary<string, object?> properties)
    {
        Dictionary<string, string> result = new(StringComparer.OrdinalIgnoreCase);

        foreach (KeyValuePair<string, object?> entry in properties)
        {
            result[entry.Key] = FormatPropertyValue(entry.Value);
        }

        return result;
    }

    private static string FormatPropertyValue(object? value)
    {
        if (value is null)
        {
            return string.Empty;
        }

        if (value is string text)
        {
            return text;
        }

        if (value is bool boolean)
        {
            return boolean ? bool.TrueString : bool.FalseString;
        }

        return JsonSerializer.Serialize(value);
    }
}