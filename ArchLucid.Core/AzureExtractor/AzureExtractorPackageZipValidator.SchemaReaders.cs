using System.IO.Compression;
using System.Text.Json;

using ArchLucid.Core.Json;

namespace ArchLucid.Core.AzureExtractor;

public static partial class AzureExtractorPackageZipValidator
{
    private static string? TryReadManifestSchemaError(ZipArchiveEntry manifestEntry)
    {
        ArgumentNullException.ThrowIfNull(manifestEntry);

        string missingOrUnreadableVersion =
            $"Missing or unreadable schemaVersion in manifest.json. Supported schema versions: {AzureExtractorZipSchema.MinimumSupportedVersion}–{AzureExtractorZipSchema.CurrentVersion}.";

        try
        {
            using Stream manifestStream = manifestEntry.Open();

            using JsonDocument document = JsonDocument.Parse(manifestStream);

            if (document.RootElement.ValueKind is not JsonValueKind.Object)
                return missingOrUnreadableVersion;

            if (!TryGetPropertyCaseInsensitive(document.RootElement, "schemaVersion", out JsonElement schemaVersionElement))
                return missingOrUnreadableVersion;

            if (!TryReadSchemaVersion(schemaVersionElement, out int schemaVersion))
            {
                return missingOrUnreadableVersion;
            }

            if (!AzureExtractorZipSchema.IsSupported(schemaVersion))
            {
                return FormatUnsupportedSchemaVersionError(schemaVersion);
            }

            return null;
        }
        catch (JsonException)
        {
            return "manifest.json is not valid JSON.";
        }
    }

    private static string FormatUnsupportedSchemaVersionError(int schemaVersion)
    {
        if (schemaVersion < MinimumSupportedSchemaVersion)
        {
            return
                $"manifest.json schemaVersion {schemaVersion} is below the required V1 GA minimum ({MinimumSupportedSchemaVersion}). Re-pack with Get-ArchLucidAzurePackage.ps1.";
        }

        return $"Unsupported manifest schemaVersion: {schemaVersion}. Supported schema versions: {AzureExtractorZipSchema.MinimumSupportedVersion}–{AzureExtractorZipSchema.CurrentVersion}.";
    }

    private static bool TryReadSchemaVersion(JsonElement element, out int schemaVersion) =>
        StrictSchemaVersionReader.TryReadSchemaVersion(element, out schemaVersion);

    private static bool TryGetPropertyCaseInsensitive(JsonElement element, string propertyName, out JsonElement value)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                continue;

            value = property.Value;

            return true;
        }

        value = default;

        return false;
    }

    private static string? TryReadResourcesSchemaError(ZipArchiveEntry resourcesEntry)
    {
        ArgumentNullException.ThrowIfNull(resourcesEntry);

        return TryReadArrayRootSchemaError(
            resourcesEntry,
            AzureExtractorPackageZipEntryNames.Resources,
            allowSingleObjectUnwrap: false);
    }

    private static string? TryReadOptionalInventoryArraySchemaError(ZipArchiveEntry entry, string entryName) =>
        TryReadArrayRootSchemaError(entry, entryName, allowSingleObjectUnwrap: true);

    private static string? TryReadArrayRootSchemaError(
        ZipArchiveEntry entry,
        string entryName,
        bool allowSingleObjectUnwrap)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            using Stream stream = entry.Open();
            using JsonDocument document = JsonDocument.Parse(stream);

            if (document.RootElement.ValueKind is JsonValueKind.Array)
            {
                return null;
            }

            if (allowSingleObjectUnwrap && AzureExtractorJsonArrayRoot.IsValidOptionalCompanionRoot(document.RootElement))
            {
                return null;
            }

            return $"{entryName} root must be a JSON array.";
        }
        catch (JsonException)
        {
            return $"{entryName} is not valid JSON.";
        }
    }
}
