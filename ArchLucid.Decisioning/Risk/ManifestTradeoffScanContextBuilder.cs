using System.Text;
using System.Text.Json;

using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.Manifest;

namespace ArchLucid.Decisioning.Risk;

internal static class ManifestTradeoffScanContextBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false,
    };

    public static ManifestTradeoffScanContext Build(ManifestDocument manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        StringBuilder textBuilder = new();
        AppendSection(textBuilder, manifest.Topology);
        AppendSection(textBuilder, manifest.Security);
        AppendSection(textBuilder, manifest.Cost);
        AppendSection(textBuilder, manifest.Constraints);
        AppendSection(textBuilder, manifest.Requirements);
        AppendSection(textBuilder, manifest.Compliance);

        foreach (string resource in manifest.Topology.Resources)
            textBuilder.AppendLine(resource);

        foreach (string pattern in manifest.Topology.SelectedPatterns)
            textBuilder.AppendLine(pattern);

        Dictionary<string, HashSet<string>> dependentsByTarget = BuildDependentsByTarget(manifest);

        List<ManifestTradeoffComponentDependencies> componentDependencies = [];
        foreach (ManifestService service in manifest.Topology.Services)
        {
            if (!string.IsNullOrWhiteSpace(service.ServiceId)
                && dependentsByTarget.TryGetValue(service.ServiceId, out HashSet<string>? dependents))
                componentDependencies.Add(new ManifestTradeoffComponentDependencies(
                    JsonSerializer.Serialize(service, JsonOptions), dependents.Count));
        }
        foreach (ManifestDatastore datastore in manifest.Topology.Datastores)
        {
            if (!string.IsNullOrWhiteSpace(datastore.DatastoreId)
                && dependentsByTarget.TryGetValue(datastore.DatastoreId, out HashSet<string>? dependents))
                componentDependencies.Add(new ManifestTradeoffComponentDependencies(
                    JsonSerializer.Serialize(datastore, JsonOptions), dependents.Count));
        }
        return new ManifestTradeoffScanContext(textBuilder.ToString().ToLowerInvariant(), componentDependencies);
    }

    private static void AppendSection(StringBuilder textBuilder, object? section)
    {
        if (section is null)
            return;

        string json = JsonSerializer.Serialize(section, JsonOptions);
        textBuilder.AppendLine(json);
    }

    private static Dictionary<string, HashSet<string>> BuildDependentsByTarget(ManifestDocument manifest)
    {
        Dictionary<string, HashSet<string>> dependentsByTarget = new(StringComparer.OrdinalIgnoreCase);

        foreach (ManifestRelationship relationship in manifest.Topology.Relationships)
        {
            if (string.IsNullOrWhiteSpace(relationship.SourceId) || string.IsNullOrWhiteSpace(relationship.TargetId))
                continue;

            if (!dependentsByTarget.TryGetValue(relationship.TargetId, out HashSet<string>? dependents))
            {
                dependents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                dependentsByTarget.Add(relationship.TargetId, dependents);
            }

            dependents.Add(relationship.SourceId);
        }

        return dependentsByTarget;
    }
}
