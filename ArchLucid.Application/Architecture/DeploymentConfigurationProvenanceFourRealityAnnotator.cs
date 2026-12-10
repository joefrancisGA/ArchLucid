using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>
///     Annotates inventory-linked deployment provenance with SA-12 four-reality drift signals
///     (observed inventory posture vs Terraform-intended properties on the same capture).
/// </summary>
public static class DeploymentConfigurationProvenanceFourRealityAnnotator
{
    public static DeploymentConfigurationProvenanceGraph Apply(
        DeploymentConfigurationProvenanceGraph graph,
        AzureInventorySnapshotDetailReadModel? inventoryDetail)
    {
        ArgumentNullException.ThrowIfNull(graph);

        if (inventoryDetail is null || inventoryDetail.Resources.Count == 0)
        {
            return graph;
        }

        FourRealityResourceAccessReader.InventoryEvidence inventoryEvidence =
            new(inventoryDetail.Resources, inventoryDetail.Properties);
        bool driftPresent = false;

        foreach (ArchitectureLinkageNode node in graph.Nodes)
        {
            if (!string.Equals(
                    node.Type,
                    ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.InventoryCloudResource,
                    StringComparison.Ordinal))
            {
                continue;
            }

            if (!node.Metadata.TryGetValue("cloudResourceId", out string? cloudResourceIdText)
                || !Guid.TryParse(cloudResourceIdText, out Guid cloudResourceId)
                || cloudResourceId == Guid.Empty)
            {
                continue;
            }

            AzureInventoryResourceRecord? resource = inventoryDetail.Resources
                .FirstOrDefault(row => row.CloudResourceId == cloudResourceId);

            if (resource is null)
            {
                graph.LineageGaps.Add($"four_reality_inventory_row_missing:{node.Id}");

                continue;
            }

            IReadOnlyDictionary<string, string> propertyBag =
                FourRealityResourceAccessReader.BuildPropertyBag(inventoryDetail, cloudResourceId);
            FourRealityAccessPosture observed = inventoryEvidence.Read(resource);
            FourRealityAccessPosture terraform = FourRealityResourceAccessReader.ReadTerraformIntendedPosture(propertyBag);
            bool drift = FourRealityResourceAccessReader.IsDrift(
                observed,
                terraform,
                FourRealityAccessPosture.Unknown,
                FourRealityAccessPosture.Unknown);

            node.Metadata["fourRealityObservedPosture"] = observed.ToString();
            node.Metadata["fourRealityTerraformPosture"] = terraform.ToString();
            node.Metadata["fourRealityDrift"] = drift ? "true" : "false";

            if (drift)
            {
                driftPresent = true;
                graph.LineageGaps.Add($"four_reality_drift:{node.Id}");
            }
        }

        if (driftPresent)
        {
            graph.LineageGaps.Add("four_reality_drift_present");
        }

        return graph;
    }
}