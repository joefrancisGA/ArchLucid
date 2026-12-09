using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>
///     Links FND-141 observed runtime ARM nodes to advisory Terraform mapping rows by scoped Azure resource id.
///     Read-only enrichment; does not infer mappings from naming similarity.
/// </summary>
public static class DeploymentConfigurationProvenanceAdvisoryJoiner
{
    public static DeploymentConfigurationProvenanceGraph ApplyAdvisoryMappings(
        DeploymentConfigurationProvenanceGraph graph,
        IReadOnlyList<AdvisoryTerraformResourceMappingRecord> mappings)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(mappings);

        bool hasObservedRuntimeNodes = graph.Nodes.Any(static node =>
            string.Equals(
                node.Type,
                ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                StringComparison.Ordinal));

        if (mappings.Count == 0)
        {
            if (hasObservedRuntimeNodes)
            {
                graph.LineageGaps.Add("advisory_terraform_mappings_absent");
            }

            return graph;
        }

        Dictionary<string, List<AdvisoryTerraformResourceMappingRecord>> byArmId = mappings
            .Where(static m => !string.IsNullOrWhiteSpace(m.AzureResourceId))
            .GroupBy(
                static m => ArmResourceIdNormalizer.Normalize(m.AzureResourceId),
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                static g => g.Key,
                static g => g.ToList(),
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

            if (!byArmId.TryGetValue(normalizedArmId, out List<AdvisoryTerraformResourceMappingRecord>? matches))
            {
                graph.LineageGaps.Add($"advisory_mapping_unknown:{node.Id}");

                continue;
            }

            if (matches.Count > 1)
            {
                graph.LineageGaps.Add($"advisory_mapping_ambiguous:{node.Id}");

                continue;
            }

            AdvisoryTerraformResourceMappingRecord mapping = matches[0];
            node.Metadata["advisoryTerraformAddress"] = mapping.TerraformAddress;
            node.Metadata["advisoryMappingId"] = mapping.MappingId.ToString("D");
            node.Metadata["advisoryGenerationMethod"] = mapping.GenerationMethod.ToString();

            string terraformNodeId = BuildTerraformResourceNodeId(mapping.TerraformAddress);

            if (graph.Nodes.All(n => !string.Equals(n.Id, terraformNodeId, StringComparison.Ordinal)))
            {
                graph.Nodes.Add(new ArchitectureLinkageNode
                {
                    Id = terraformNodeId,
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformResource,
                    ReferenceId = mapping.TerraformAddress,
                    Name = mapping.TerraformAddress,
                    Metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["source"] = "advisory_terraform_mapping",
                    },
                });
            }

            graph.Edges.Add(new ArchitectureLinkageEdge
            {
                Id = $"advisoryObserved:{node.Id}->{terraformNodeId}",
                Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ObservedFrom,
                FromNodeId = node.Id,
                ToNodeId = terraformNodeId,
                Metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["advisoryMappingId"] = mapping.MappingId.ToString("D"),
                },
            });
        }

        return graph;
    }

    private static string BuildTerraformResourceNodeId(string terraformAddress) =>
        $"tfres:{terraformAddress.Trim().ToLowerInvariant()}";
}