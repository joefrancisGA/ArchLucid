using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class TerraformShowJsonDeploymentProvenanceGraphTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut =
        new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);

    [Fact]
    public void BuildDeploymentProvenanceGraph_nested_module_resource_and_arm_link()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "nested.tfstate.json",
            Format = "terraform-show-json",
            DeclarationId = "decl-nested-1",
            Content =
                """
                {
                  "values": {
                    "root_module": {
                      "child_modules": [
                        {
                          "address": "module.network",
                          "resources": [
                            {
                              "address": "module.network.azurerm_subnet.internal",
                              "type": "azurerm_subnet",
                              "name": "internal",
                              "mode": "managed",
                              "values": {
                                "id": "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/internal"
                              }
                            }
                          ]
                        }
                      ]
                    }
                  }
                }
                """,
        };

        DeploymentConfigurationProvenanceGraph graph = _sut.BuildDeploymentProvenanceGraph(decl);

        graph.DeclarationId.Should().Be("decl-nested-1");
        graph.Nodes.Should().Contain(n =>
            n.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformModuleInstance
            && n.ReferenceId == "module.network");
        graph.Nodes.Should().Contain(n =>
            n.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource);
        graph.Edges.Should().Contain(e =>
            e.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Edges.DerivedFrom
            && e.FromNodeId == "module:module.network"
            && e.ToNodeId == "module:root");
        graph.Edges.Should().Contain(e =>
            e.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Edges.DeployedBy
            && e.FromNodeId == "tfres:module.network.azurerm_subnet.internal"
            && e.ToNodeId == "module:module.network");
        graph.Edges.Should().Contain(e =>
            e.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ObservedFrom
            && e.FromNodeId.StartsWith("arm:", StringComparison.Ordinal));
    }

    [Fact]
    public void BuildDeploymentProvenanceGraph_records_explicit_depends_on_and_does_not_infer_module_version_from_name()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "deps.tfstate.json",
            Format = "terraform-show-json",
            DeclarationId = "decl-deps-1",
            Content =
                """
                {
                  "values": {
                    "root_module": {
                      "resources": [
                        {
                          "address": "azurerm_resource_group.app",
                          "type": "azurerm_resource_group",
                          "name": "app",
                          "mode": "managed",
                          "values": { "id": "/subscriptions/000/resourceGroups/rg-app" },
                          "depends_on": ["azurerm_resource_group.hub"]
                        },
                        {
                          "address": "azurerm_resource_group.hub",
                          "type": "azurerm_resource_group",
                          "name": "hub",
                          "mode": "managed",
                          "values": { "id": "/subscriptions/000/resourceGroups/rg-hub" }
                        }
                      ],
                      "child_modules": [
                        {
                          "address": "module.storage_v12",
                          "module_source": "git::https://example.invalid/modules.git//storage?ref=v12.0.0"
                        }
                      ]
                    }
                  }
                }
                """,
        };

        DeploymentConfigurationProvenanceGraph graph = _sut.BuildDeploymentProvenanceGraph(decl);

        graph.Edges.Should().Contain(e =>
            e.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ExplicitDependsOn
            && e.FromNodeId == "tfres:azurerm_resource_group.app"
            && e.ToNodeId == "tfres:azurerm_resource_group.hub");
        ArchitectureLinkageEdge configured = graph.Edges.Single(e =>
            e.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ConfiguredBy
            && e.FromNodeId == "module:module.storage_v12");
        configured.Metadata["moduleSource"].Should().Contain("storage");
        configured.Metadata.Should().NotContainKey("moduleVersion");
    }

    [Fact]
    public void BuildDeploymentProvenanceGraph_empty_content_records_gap()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "empty.json",
            Format = "terraform-show-json",
            DeclarationId = "decl-empty",
            Content = string.Empty,
        };

        DeploymentConfigurationProvenanceGraph graph = _sut.BuildDeploymentProvenanceGraph(decl);

        graph.LineageGaps.Should().Contain("empty_declaration_content");
        graph.Nodes.Should().BeEmpty();
    }
}