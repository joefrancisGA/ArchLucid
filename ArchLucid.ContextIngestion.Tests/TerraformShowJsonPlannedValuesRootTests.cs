using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class TerraformShowJsonPlannedValuesRootTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(
        Microsoft.Extensions.Logging.Abstractions.NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);

    [Fact]
    public async Task ParseAsync_planned_values_root_module_emits_canonical_resource()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "plan.json",
            Format = "terraform-show-json",
            DeclarationId = "plan-1",
            Content = """
                      {
                        "format_version": "1.2",
                        "planned_values": {
                          "root_module": {
                            "resources": [
                              {
                                "address": "azurerm_resource_group.main",
                                "type": "azurerm_resource_group",
                                "name": "main",
                                "mode": "managed",
                                "provider_name": "registry.terraform.io/hashicorp/azurerm",
                                "values": { "name": "rg-a" }
                              }
                            ]
                          }
                        }
                      }
                      """,
        };

        IReadOnlyList<CanonicalObject> result = await _sut.ParseAsync(declaration, CancellationToken.None);

        result.Should().ContainSingle();
        result[0].Properties["terraformType"].Should().Be("azurerm_resource_group");
    }

    [Fact]
    public async Task ParseAsync_camel_case_planned_values_preserves_resource_identity()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "camel-case-plan.json",
            Format = "terraform-show-json",
            DeclarationId = "reporting-plan",
            Content = """
                      {
                        "plannedValues": {
                          "root_module": {
                            "resources": [{
                              "address": "azurerm_resource_group.reporting",
                              "type": "azurerm_resource_group",
                              "name": "reporting",
                              "mode": "managed",
                              "provider_name": "registry.terraform.io/hashicorp/azurerm",
                              "values": { "name": "example-reporting" }
                            }]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject resource = objects.Should().ContainSingle().Subject;
        resource.Name.Should().Be("azurerm_resource_group.reporting");
        resource.SourceId.Should().Be("reporting-plan");
    }
}
