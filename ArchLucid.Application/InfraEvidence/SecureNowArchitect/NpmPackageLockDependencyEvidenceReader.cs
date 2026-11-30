using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class NpmPackageLockDependencyEvidenceReader
{
    public static DependencyInventoryRead Read(string json, string artifactId, DateTimeOffset observedAt)
    {
        if (string.IsNullOrWhiteSpace(artifactId))
            return new([], false);

        var observations = new List<DependencyObservation>();
        bool complete = true;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 64 });
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("packages", out JsonElement packages) ||
                packages.ValueKind != JsonValueKind.Object)
                return new([], false);

            foreach (JsonProperty entry in packages.EnumerateObject())
            {
                if (string.Equals(entry.Name, string.Empty, StringComparison.Ordinal))
                {
                    ReadRootDeclared(entry.Value, artifactId, observedAt, observations, ref complete);
                    continue;
                }

                if (!TryReadResolved(entry.Name, entry.Value, artifactId, observedAt, out DependencyObservation? resolved))
                {
                    complete = false;
                    continue;
                }

                if (resolved is not null)
                    observations.Add(resolved);
            }

            return new(observations.Distinct().ToArray(), complete);
        }
        catch (JsonException)
        {
            return new([], false);
        }
    }

    private static void ReadRootDeclared(
        JsonElement rootPackage, string artifactId, DateTimeOffset observedAt,
        List<DependencyObservation> observations, ref bool complete)
    {
        if (!rootPackage.TryGetProperty("dependencies", out JsonElement dependencies) ||
            dependencies.ValueKind != JsonValueKind.Object)
            return;

        foreach (JsonProperty dependency in dependencies.EnumerateObject())
        {
            string? version = dependency.Value.ValueKind == JsonValueKind.String
                ? dependency.Value.GetString() : null;
            if (MaliciousDependencyMatcher.NormalizeVersion("npm", version) is null)
            {
                complete = false;
                continue;
            }

            if (MaliciousDependencyMatcher.NormalizePackage("npm", dependency.Name) is null)
            {
                complete = false;
                continue;
            }

            observations.Add(new("npm", dependency.Name, version,
                DependencyEvidenceKind.Declared, artifactId, observedAt));
        }
    }

    private static bool TryReadResolved(
        string path, JsonElement package, string artifactId, DateTimeOffset observedAt,
        out DependencyObservation? observation)
    {
        observation = null;
        const string prefix = "node_modules/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        string? name = PackageNameFromLockPath(path);
        if (name is null)
            return false;

        if (!package.TryGetProperty("version", out JsonElement versionElement) ||
            versionElement.ValueKind != JsonValueKind.String)
            return false;

        string? version = versionElement.GetString();
        if (MaliciousDependencyMatcher.NormalizePackage("npm", name) is null ||
            MaliciousDependencyMatcher.NormalizeVersion("npm", version) is null)
            return false;

        observation = new("npm", name, version, DependencyEvidenceKind.Resolved, artifactId, observedAt);
        return true;
    }

    internal static string? PackageNameFromLockPath(string path)
    {
        const string marker = "node_modules/";
        int index = path.LastIndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
            return null;

        string name = path[(index + marker.Length)..];
        return name.Length == 0 ? null : name;
    }
}
