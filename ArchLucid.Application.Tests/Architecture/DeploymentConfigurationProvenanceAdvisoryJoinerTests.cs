using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class DeploymentConfigurationProvenanceAdvisoryJoinerTests
{
    [Fact]
    public void ApplyAdvisoryMappings_links_observed_arm_node_to_terraform_address()
    {
        const string armId =
            "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/internal";

        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-1",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = "arm:observed-1",
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                    ReferenceId = armId,
                    Name = "internal",
                },
            ],
        };

        AdvisoryTerraformResourceMappingRecord mapping = new()
        {
            MappingId = Guid.NewGuid(),
            SnapshotId = Guid.NewGuid(),
            AzureResourceId = armId,
            TerraformAddress = "module.network.azurerm_subnet.internal",
            GenerationMethod = AdvisoryTerraformGenerationMethod.AztfexportPrimary,
        };

        DeploymentConfigurationProvenanceGraph enriched =
            DeploymentConfigurationProvenanceAdvisoryJoiner.ApplyAdvisoryMappings(graph, [mapping]);

        enriched.Nodes.Should().Contain(n =>
            n.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformResource
            && n.ReferenceId == mapping.TerraformAddress);
        enriched.Edges.Should().Contain(e =>
            e.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ObservedFrom
            && e.FromNodeId == "arm:observed-1");
        enriched.Nodes
            .Single(n => n.Id == "arm:observed-1")
            .Metadata["advisoryTerraformAddress"]
            .Should()
            .Be(mapping.TerraformAddress);
    }

    [Fact]
    public void ApplyAdvisoryMappings_records_ambiguous_when_multiple_mappings_share_arm_id()
    {
        const string armId =
            "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-2",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = "arm:observed-2",
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                    ReferenceId = armId,
                    Name = "sa1",
                },
            ],
        };

        List<AdvisoryTerraformResourceMappingRecord> mappings =
        [
            new()
            {
                MappingId = Guid.NewGuid(),
                SnapshotId = Guid.NewGuid(),
                AzureResourceId = armId,
                TerraformAddress = "azurerm_storage_account.one",
                GenerationMethod = AdvisoryTerraformGenerationMethod.AztfexportPrimary,
            },
            new()
            {
                MappingId = Guid.NewGuid(),
                SnapshotId = Guid.NewGuid(),
                AzureResourceId = armId,
                TerraformAddress = "azurerm_storage_account.two",
                GenerationMethod = AdvisoryTerraformGenerationMethod.AztfexportPrimary,
            },
        ];

        DeploymentConfigurationProvenanceGraph enriched =
            DeploymentConfigurationProvenanceAdvisoryJoiner.ApplyAdvisoryMappings(graph, mappings);

        enriched.LineageGaps.Should().Contain(g => g.StartsWith("advisory_mapping_ambiguous:", StringComparison.Ordinal));
    }
}