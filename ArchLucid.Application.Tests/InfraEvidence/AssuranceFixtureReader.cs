using System.Text.Json;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>Loads pinned JSON under <c>tests/assurance/{scopeFolder}</c> by walking up from the test binary.</summary>
internal static class AssuranceFixtureReader
{
    public static JsonDocument ReadJson(string scopeFolder, string filename)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(filename);

        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string file = Path.Combine(dir.FullName, "tests", "assurance", scopeFolder, filename);

            if (File.Exists(file))
                return JsonDocument.Parse(File.ReadAllBytes(file));
        }

        throw new FileNotFoundException(
            $"Assurance fixture '{scopeFolder}/{filename}' was not found under tests/assurance.",
            filename);
    }
}
