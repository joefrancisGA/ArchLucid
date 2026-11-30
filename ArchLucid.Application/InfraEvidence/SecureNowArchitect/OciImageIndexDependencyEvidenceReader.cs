using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class OciImageIndexDependencyEvidenceReader
{
  public static DependencyInventoryRead Read(string json, string artifactId, DateTimeOffset observedAt)
  {
    if (string.IsNullOrWhiteSpace(artifactId))
      return new([], false);
    var observations = new List<DependencyObservation>();
    bool complete = true;
    try
    {
      using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32 });
      JsonElement root = document.RootElement;
      if (!root.TryGetProperty("manifests", out JsonElement manifests) ||
          manifests.ValueKind != JsonValueKind.Array)
        return new([], false);
      foreach (JsonElement manifest in manifests.EnumerateArray())
      {
        if (!TryReadManifest(manifest, artifactId, observedAt, out DependencyObservation? observation))
        {
          complete = false;
          continue;
        }
        if (observation is not null)
          observations.Add(observation);
      }
      return new(observations.Distinct().ToArray(), complete);
    }
    catch (JsonException)
    {
      return new([], false);
    }
  }

  private static bool TryReadManifest(
    JsonElement manifest, string artifactId, DateTimeOffset observedAt,
    out DependencyObservation? observation)
  {
    observation = null;
    if (!manifest.TryGetProperty("annotations", out JsonElement annotations) ||
        annotations.ValueKind != JsonValueKind.Object)
      return false;
  string? refName = annotations.TryGetProperty("org.opencontainers.image.ref.name", out JsonElement refElement) &&
        refElement.ValueKind == JsonValueKind.String ? refElement.GetString() : null;
  string? version = annotations.TryGetProperty("org.opencontainers.image.version", out JsonElement versionElement) &&
        versionElement.ValueKind == JsonValueKind.String ? versionElement.GetString() : null;
    if (string.IsNullOrWhiteSpace(refName))
      return false;
    int tagStart = refName.LastIndexOf(':');
    if (tagStart > 0 && string.IsNullOrWhiteSpace(version))
      version = refName[(tagStart + 1)..];
    if (tagStart > 0)
      refName = refName[..tagStart];
    if (MaliciousDependencyMatcher.NormalizePackage("docker", refName) is null ||
        MaliciousDependencyMatcher.NormalizeVersion("docker", version) is null)
      return false;
    observation = new("docker", refName, version, DependencyEvidenceKind.Installed, artifactId, observedAt);
    return true;
  }
}
