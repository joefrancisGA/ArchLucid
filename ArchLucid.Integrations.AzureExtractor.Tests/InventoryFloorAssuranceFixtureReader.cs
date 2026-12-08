using System.Text;
using System.Text.Json;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

internal static class InventoryFloorAssuranceFixtureReader
{
    public static JsonDocument ReadJson(string scopeFolder, string filename)
    {
        string text = ReadText(scopeFolder, filename);
        return JsonDocument.Parse(text);
    }

    public static string ReadText(string scopeFolder, string filename)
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

    public static IReadOnlyList<string> ListInventoryFloorManifestFilenames()
    {
        string relativeDir = Path.Combine("tests", "assurance", "inventory-floor");

        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string folder = Path.Combine(dir.FullName, relativeDir);

            if (!Directory.Exists(folder))
            {
                continue;
            }

            return Directory
                .EnumerateFiles(folder, "fnd189-*-flattened-key-manifest.json")
                .Select(Path.GetFileName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .OrderBy(name => name, StringComparer.Ordinal)
                .Cast<string>()
                .ToList();
        }

        throw new DirectoryNotFoundException($"Inventory-floor assurance folder '{relativeDir}' was not found.");
    }

    public static string ResolveFixtureFilenameForManifest(string manifestFilename)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestFilename);

        if (!manifestFilename.EndsWith("-flattened-key-manifest.json", StringComparison.Ordinal))
        {
            throw new ArgumentException("Manifest filename must end with '-flattened-key-manifest.json'.", nameof(manifestFilename));
        }

        string prefix = manifestFilename[..^"-flattened-key-manifest.json".Length];
        return $"{prefix}-fixture-arm-resource.json";
    }
}