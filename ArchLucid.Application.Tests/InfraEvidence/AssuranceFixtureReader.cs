using System.Text.Json;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>Loads pinned JSON under <c>tests/assurance/{scopeFolder}</c> by walking up from the test binary.</summary>
internal static class AssuranceFixtureReader
{
    public static JsonDocument ReadJson(string scopeFolder, string filename)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(filename);

        string relativePath = Path.Combine("tests", "assurance", scopeFolder, filename);
        string searchRoot = AppContext.BaseDirectory;
        string? lastCandidate = null;

        for (DirectoryInfo? dir = new(searchRoot); dir is not null; dir = dir.Parent)
        {
            string file = Path.Combine(dir.FullName, relativePath);
            lastCandidate = file;

            if (File.Exists(file))
                return JsonDocument.Parse(File.ReadAllBytes(file));
        }

        throw new FileNotFoundException(
            $"Assurance fixture '{relativePath}' was not found. Search started at '{searchRoot}'. Last candidate '{lastCandidate}'.",
            relativePath);
    }
}
