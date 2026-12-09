using ArchLucid.Application.Architecture;
using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class DeploymentProvenanceSystemicRootCauseAnalyzerTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _parser =
        new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);

    [Fact]
    public void IdentifyCandidates_emits_candidate_when_module_deploys_multiple_resources()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "shared-module.tfstate.json",
            Format = "terraform-show-json",
            DeclarationId = "decl-shared-mod",
            Content =
                """
                {
                  "values": {
                    "root_module": {
                      "child_modules": [
                        {
                          "address": "module.shared",
                          "resources": [
                            {
                              "address": "module.shared.azurerm_subnet.a",
                              "type": "azurerm_subnet",
                              "name": "a",
                              "mode": "managed",
                              "values": {
                                "id": "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/a"
                              }
                            },
                            {
                              "address": "module.shared.azurerm_subnet.b",
                              "type": "azurerm_subnet",
                              "name": "b",
                              "mode": "managed",
                              "values": {
                                "id": "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/b"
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

        DeploymentConfigurationProvenanceGraph graph = _parser.BuildDeploymentProvenanceGraph(decl);

        IReadOnlyList<SystemicRootCauseCandidate> candidates =
            DeploymentProvenanceSystemicRootCauseAnalyzer.IdentifyCandidates([graph]);

        candidates.Should().ContainSingle();
        SystemicRootCauseCandidate candidate = candidates[0];
        candidate.AttributionStatus.Should().Be(SystemicRootCauseAttributionStatus.Candidate);
        candidate.SharedCauseKind.Should().Be(
            DeploymentProvenanceSystemicRootCauseAnalyzer.SharedCauseKindTerraformModuleInstance);
        candidate.SharedModuleReferenceId.Should().Be("module.shared");
        candidate.AffectedTerraformResourceNodeIds.Should().HaveCount(2);
        candidate.AffectedObservedRuntimeNodeIds.Should().HaveCount(2);
        candidate.EvidenceEdgeIds.Should().HaveCount(2);
    }

    [Fact]
    public void IdentifyCandidates_skips_single_resource_module()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "single.tfstate.json",
            Format = "terraform-show-json",
            DeclarationId = "decl-single",
            Content =
                """
                {
                  "values": {
                    "root_module": {
                      "resources": [
                        {
                          "address": "azurerm_resource_group.rg",
                          "type": "azurerm_resource_group",
                          "name": "rg",
                          "mode": "managed",
                          "values": { "id": "/subscriptions/000/resourceGroups/rg" }
                        }
                      ]
                    }
                  }
                }
                """,
        };

        DeploymentConfigurationProvenanceGraph graph = _parser.BuildDeploymentProvenanceGraph(decl);

        DeploymentProvenanceSystemicRootCauseAnalyzer.IdentifyCandidates([graph]).Should().BeEmpty();
    }
}