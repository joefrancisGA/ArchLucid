using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class ContainerWorkloadImageDependencyEvidenceReader
{
    // Observed container image pins from authorized workload manifests (for example Kubernetes Pod JSON).
    // Describes what was declared for execution, not proof the image was pulled or packages were installed.
    public static DependencyInventoryRead Read(string json, string artifactId, DateTimeOffset observedAt)
    {
        if (string.IsNullOrWhiteSpace(artifactId))
            return new([], false);

        var observations = new List<DependencyObservation>();
        bool complete = true;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 48 });
            ReadContainers(document.RootElement, artifactId, observedAt, observations, ref complete);
            return new(observations.Distinct().ToArray(), complete);
        }
        catch (JsonException)
        {
            return new([], false);
        }
    }

    private static void ReadContainers(
        JsonElement element, string artifactId, DateTimeOffset observedAt,
        List<DependencyObservation> observations, ref bool complete)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("image", out JsonElement image) &&
                image.ValueKind == JsonValueKind.String &&
                TryObservation(image.GetString(), artifactId, observedAt, out DependencyObservation? observation))
                observations.Add(observation);
            else if (element.TryGetProperty("image", out _))
                complete = false;

            if (element.TryGetProperty("containers", out JsonElement containers))
                VisitContainerArray(containers, artifactId, observedAt, observations, ref complete);

            if (element.TryGetProperty("initContainers", out JsonElement initContainers))
                VisitContainerArray(initContainers, artifactId, observedAt, observations, ref complete);

            if (element.TryGetProperty("spec", out JsonElement spec))
                ReadContainers(spec, artifactId, observedAt, observations, ref complete);

            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    ReadContainers(property.Value, artifactId, observedAt, observations, ref complete);
            }

            return;
        }

        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in element.EnumerateArray())
                ReadContainers(item, artifactId, observedAt, observations, ref complete);
        }
    }

    private static void VisitContainerArray(
        JsonElement containers, string artifactId, DateTimeOffset observedAt,
        List<DependencyObservation> observations, ref bool complete)
    {
        if (containers.ValueKind != JsonValueKind.Array)
        {
            complete = false;
            return;
        }

        foreach (JsonElement container in containers.EnumerateArray())
            ReadContainers(container, artifactId, observedAt, observations, ref complete);
    }

    private static bool TryObservation(
        string? imageReference, string artifactId, DateTimeOffset observedAt,
        out DependencyObservation observation)
    {
        observation = null!;
        if (string.IsNullOrWhiteSpace(imageReference))
            return false;

        string trimmed = imageReference.Trim();
        if (trimmed.Contains('@', StringComparison.Ordinal) ||
            string.Equals(trimmed, "latest", StringComparison.OrdinalIgnoreCase))
            return false;

        int tagStart = trimmed.LastIndexOf(':');
        int slashBeforeTag = trimmed.LastIndexOf('/');
        if (tagStart <= 0 || tagStart < slashBeforeTag)
            return false;

        string package = trimmed[..tagStart];
        string version = trimmed[(tagStart + 1)..];
        if (package.Length == 0 || version.Length == 0)
            return false;

        if (MaliciousDependencyMatcher.NormalizePackage("docker", package) is null ||
            MaliciousDependencyMatcher.NormalizeVersion("docker", version) is null)
            return false;

        observation = new("docker", package, version, DependencyEvidenceKind.Installed, artifactId, observedAt);
        return true;
    }
}
