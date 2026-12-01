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

        Dictionary<string, int> fanIn = BuildDependencyFanIn(manifest);

        List<ManifestTradeoffComponentDependencies> componentDependencies = [];
        foreach (ManifestService service in manifest.Topology.Services)
        {
            if (!string.IsNullOrWhiteSpace(service.ServiceId) && fanIn.TryGetValue(service.ServiceId, out int count))
                componentDependencies.Add(new ManifestTradeoffComponentDependencies(
                    JsonSerializer.Serialize(service, JsonOptions), count));
        }
        foreach (ManifestDatastore datastore in manifest.Topology.Datastores)
        {
            if (!string.IsNullOrWhiteSpace(datastore.DatastoreId) && fanIn.TryGetValue(datastore.DatastoreId, out int count))
                componentDependencies.Add(new ManifestTradeoffComponentDependencies(
                    JsonSerializer.Serialize(datastore, JsonOptions), count));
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

    private static Dictionary<string, int> BuildDependencyFanIn(ManifestDocument manifest)
    {
        Dictionary<string, int> fanIn = new(StringComparer.OrdinalIgnoreCase);

        foreach (ManifestRelationship relationship in manifest.Topology.Relationships)
        {
            if (string.IsNullOrWhiteSpace(relationship.TargetId))
                continue;

            fanIn.TryGetValue(relationship.TargetId, out int current);
            fanIn[relationship.TargetId] = current + 1;
        }

        return fanIn;
    }
}
