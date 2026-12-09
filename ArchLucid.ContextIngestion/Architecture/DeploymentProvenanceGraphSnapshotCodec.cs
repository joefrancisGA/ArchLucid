using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Context;

namespace ArchLucid.ContextIngestion.Architecture;

/// <summary>Serializes FND-141 deployment provenance graphs into <see cref="Contracts.Persistence.Context.ContextSnapshot.SourceHashes" />.</summary>
public static class DeploymentProvenanceGraphSnapshotCodec
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static string Serialize(IReadOnlyList<DeploymentConfigurationProvenanceGraph> graphs)
    {
        ArgumentNullException.ThrowIfNull(graphs);

        if (graphs.Count == 0)
        {
            return "[]";
        }

        return JsonSerializer.Serialize(graphs, SerializerOptions);
    }

    public static IReadOnlyList<DeploymentConfigurationProvenanceGraph> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        List<DeploymentConfigurationProvenanceGraph>? graphs =
            JsonSerializer.Deserialize<List<DeploymentConfigurationProvenanceGraph>>(json, SerializerOptions);

        return graphs ?? [];
    }

    public static IReadOnlyList<DeploymentConfigurationProvenanceGraph> ReadFromSnapshot(ContextSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!snapshot.SourceHashes.TryGetValue(ContextScopeMetadataKeys.DeploymentProvenanceGraphs, out string? json))
        {
            return [];
        }

        return Deserialize(json);
    }
}