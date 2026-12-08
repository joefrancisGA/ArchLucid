using System.Text;
using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd189StorageManifestTests
{
    [Fact]
    public void Storage_fixture_satisfies_promised_flattened_keys_after_expander_and_auto_flatten()
    {
        using JsonDocument fixture = ReadAssuranceJson("inventory-floor", "fnd189-storage-fixture-arm-resource.json");
        string manifestJson = ReadAssuranceText("inventory-floor", "fnd189-storage-flattened-key-manifest.json");
        AzureInventoryFlattenedKeyManifest manifest = AzureInventoryFlattenedKeyManifest.Parse(manifestJson);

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

        AzureInventoryFlattenedKeyManifestEntry entry = manifest.Entries.Should().ContainSingle().Subject;
        entry.ResourceType.Should().Be(resourceType);

        IReadOnlyList<string> missing =
            AzureInventoryFlattenedKeyManifest.FindMissingPromisedKeys(entry, flattened);

        missing.Should().BeEmpty($"missing promised keys: {string.Join(", ", missing)}");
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

    private static JsonDocument ReadAssuranceJson(string scopeFolder, string filename)
    {
        string text = ReadAssuranceText(scopeFolder, filename);
        return JsonDocument.Parse(text);
    }

    private static string ReadAssuranceText(string scopeFolder, string filename)
    {
        string relativePath = Path.Combine("tests", "assurance", scopeFolder, filename);
        string? lastCandidate = null;

        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string file = Path.Combine(dir.FullName, relativePath);
            lastCandidate = file;

            if (File.Exists(file))
            {
                return File.ReadAllText(file, Encoding.UTF8);
            }
        }

        throw new FileNotFoundException(
            $"Assurance fixture '{relativePath}' was not found. Last candidate '{lastCandidate}'.",
            relativePath);
    }
}