using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>
///     Links FND-141 observed runtime ARM nodes to canonical Azure inventory resource rows by scoped resource id.
///     Read-only enrichment; does not infer mappings from naming similarity.
/// </summary>
public static class DeploymentConfigurationProvenanceInventoryJoiner
{
    public static DeploymentConfigurationProvenanceGraph ApplyInventoryResources(
        DeploymentConfigurationProvenanceGraph graph,
        AzureInventorySnapshotDetailReadModel? inventoryDetail)
    {
        ArgumentNullException.ThrowIfNull(graph);

        if (inventoryDetail is null || inventoryDetail.Resources.Count == 0)
        {
            bool hasObservedRuntimeNodes = graph.Nodes.Any(static node =>
                string.Equals(
                    node.Type,
                    ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                    StringComparison.Ordinal));

            if (hasObservedRuntimeNodes)
            {
                graph.LineageGaps.Add("inventory_snapshot_detail_absent");
            }

            return graph;
        }

        Dictionary<string, List<AzureInventoryResourceRecord>> byArmId = inventoryDetail.Resources
            .Where(static resource => !string.IsNullOrWhiteSpace(resource.AzureResourceId))
            .GroupBy(
                static resource => ArmResourceIdNormalizer.Normalize(resource.AzureResourceId),
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                static group => group.Key,
                static group => group.ToList(),
                StringComparer.OrdinalIgnoreCase);

        List<ArchitectureLinkageNode> observedRuntimeNodes = graph.Nodes
            .Where(static node => string.Equals(
                node.Type,
                ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                StringComparison.Ordinal))
            .ToList();

        foreach (ArchitectureLinkageNode node in observedRuntimeNodes)
        {
            string normalizedArmId = ArmResourceIdNormalizer.Normalize(node.ReferenceId);

            if (normalizedArmId.Length == 0)
            {
                graph.LineageGaps.Add($"inventory_resource_unknown:{node.Id}");

                continue;
            }

            if (!byArmId.TryGetValue(normalizedArmId, out List<AzureInventoryResourceRecord>? matches))
            {
                graph.LineageGaps.Add($"inventory_resource_unknown:{node.Id}");

                continue;
            }

            if (matches.Count > 1)
            {
                graph.LineageGaps.Add($"inventory_resource_ambiguous:{node.Id}");

                continue;
            }

            AzureInventoryResourceRecord resource = matches[0];
            string inventoryNodeId = BuildInventoryNodeId(resource);

            if (graph.Nodes.All(existing => !string.Equals(existing.Id, inventoryNodeId, StringComparison.Ordinal)))
            {
                graph.Nodes.Add(new ArchitectureLinkageNode
                {
                    Id = inventoryNodeId,
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.InventoryCloudResource,
                    ReferenceId = resource.AzureResourceId,
                    Name = string.IsNullOrWhiteSpace(resource.ResourceGroup)
                        ? resource.AzureResourceId
                        : resource.ResourceGroup,
                    Metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["inventorySnapshotId"] = resource.SnapshotId.ToString("D"),
                        ["cloudResourceId"] = resource.CloudResourceId?.ToString("D") ?? string.Empty,
                        ["resourceType"] = resource.ResourceType ?? string.Empty,
                        ["source"] = "azure_inventory_snapshot",
                    },
                });
            }

            graph.Edges.Add(new ArchitectureLinkageEdge
            {
                Id = $"inventoryLink:{node.Id}->{inventoryNodeId}",
                Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.LinkedToInventory,
                FromNodeId = node.Id,
                ToNodeId = inventoryNodeId,
                Metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["inventorySnapshotId"] = resource.SnapshotId.ToString("D"),
                },
            });
        }

        return graph;
    }

    private static string BuildInventoryNodeId(AzureInventoryResourceRecord resource)
    {
        Guid cloudResourceId = resource.CloudResourceId ?? Guid.Empty;

        return cloudResourceId != Guid.Empty
            ? $"inventory:{cloudResourceId:D}"
            : $"inventoryRow:{resource.ResourceRowId:D}";
    }
}