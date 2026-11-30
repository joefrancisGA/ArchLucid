using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class NuGetPackagesLockDependencyEvidenceReader
{
  public static DependencyInventoryRead Read(string json, string artifactId, DateTimeOffset observedAt)
  {
    if (string.IsNullOrWhiteSpace(artifactId))
      return new([], false);
    var observations = new List<DependencyObservation>();
    bool complete = true;
    try
    {
      using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 48 });
      JsonElement root = document.RootElement;
      if (root.ValueKind != JsonValueKind.Object)
        return new([], false);
      if (!root.TryGetProperty("dependencies", out JsonElement dependencies) ||
          dependencies.ValueKind != JsonValueKind.Object)
        return new([], false);
      VisitFrameworkMap(dependencies, artifactId, observedAt, observations, ref complete);
      return new(observations.Distinct().ToArray(), complete);
    }
    catch (JsonException)
    {
      return new([], false);
    }
  }

  private static void VisitFrameworkMap(
    JsonElement map, string artifactId, DateTimeOffset observedAt,
    List<DependencyObservation> observations, ref bool complete)
  {
    foreach (JsonProperty property in map.EnumerateObject())
    {
      if (property.Value.ValueKind != JsonValueKind.Object)
      {
        complete = false;
        continue;
      }
      if (property.Value.TryGetProperty("resolved", out JsonElement resolved) &&
          resolved.ValueKind == JsonValueKind.String)
        TryAddPackage(property.Name, resolved.GetString(), artifactId, observedAt, DependencyEvidenceKind.Resolved,
          observations, ref complete);
      else if (property.Value.TryGetProperty("version", out JsonElement version) &&
               version.ValueKind == JsonValueKind.String)
        TryAddPackage(property.Name, version.GetString(), artifactId, observedAt, DependencyEvidenceKind.Declared,
          observations, ref complete);
      else
        VisitFrameworkMap(property.Value, artifactId, observedAt, observations, ref complete);
    }
  }

  private static void TryAddPackage(
    string package, string? version, string artifactId, DateTimeOffset observedAt,
    DependencyEvidenceKind kind, List<DependencyObservation> observations, ref bool complete)
  {
    if (MaliciousDependencyMatcher.NormalizePackage("nuget", package) is null ||
        MaliciousDependencyMatcher.NormalizeVersion("nuget", version) is null)
    {
      complete = false;
      return;
    }
    observations.Add(new("nuget", package, version, kind, artifactId, observedAt));
  }
}
