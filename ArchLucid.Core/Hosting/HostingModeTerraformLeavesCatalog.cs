using System.Reflection;
using System.Text.Json;

namespace ArchLucid.Core.Hosting;

/// <summary>
///     Embedded FND-199 hosting-mode Terraform leaf declaration (ADR 0104 module reuse).
/// </summary>
public static class HostingModeTerraformLeavesCatalog
{
    private const string EmbeddedResourceName =
        "ArchLucid.Core.Hosting.hosting-mode-terraform-leaves.v1.json";

    private static readonly Lazy<HostingModeTerraformLeavesDocument> LazyDocument = new(LoadDocument);

    public static HostingModeTerraformLeavesDocument Document => LazyDocument.Value;

    public static HostingModeTerraformLeavesEntry GetModeEntry(string normalizedHostingMode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedHostingMode);

        if (!Document.HostingModes.TryGetValue(normalizedHostingMode, out HostingModeTerraformLeavesEntry? entry)
            || entry is null)
        {
            throw new InvalidOperationException(
                $"Hosting mode '{normalizedHostingMode}' is not declared in hosting-mode-terraform-leaves.v1.json.");
        }

        return entry;
    }

    private static HostingModeTerraformLeavesDocument LoadDocument()
    {
        Assembly assembly = typeof(HostingModeTerraformLeavesCatalog).Assembly;

        using Stream? stream = assembly.GetManifestResourceStream(EmbeddedResourceName);

        if (stream is null)
        {
            throw new InvalidOperationException(
                $"Embedded hosting-mode Terraform leaves resource '{EmbeddedResourceName}' was not found.");
        }

        using StreamReader reader = new(stream);
        string json = reader.ReadToEnd();

        HostingModeTerraformLeavesDocument? document =
            JsonSerializer.Deserialize<HostingModeTerraformLeavesDocument>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (document is null)
        {
            throw new InvalidOperationException(
                "Failed to deserialize embedded hosting-mode-terraform-leaves.v1.json.");
        }

        return document;
    }
}