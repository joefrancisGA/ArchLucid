using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonScheduledTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_scheduled_maps_tf_scheduled_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "scheduled.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","scheduled":true,"mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Properties["tf.scheduled"].Should().Be("true");
    }

    [Fact]
    public async Task ParseAsync_distinguishes_explicit_false_schedule_from_an_omitted_schedule()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "schedule-false-and-omitted.json",
            Format = "terraform-show-json",
            DeclarationId = "schedule-false-and-omitted",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [
                              {
                                "type": "azurerm_resource_group",
                                "name": "explicit",
                                "mode": "managed",
                                "provider_name": "registry.terraform.io/hashicorp/azurerm",
                                "scheduled": false,
                                "values": { "name": "rg-explicit" }
                              },
                              {
                                "type": "azurerm_resource_group",
                                "name": "unknown",
                                "mode": "managed",
                                "provider_name": "registry.terraform.io/hashicorp/azurerm",
                                "values": { "name": "rg-unknown" }
                              }
                            ]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        objects.Should().HaveCount(2);

        objects.Should().ContainSingle(resource => resource.Name == "azurerm_resource_group.explicit")
            .Which.Properties.Should().Contain("tf.scheduled", "false");

        objects.Should().ContainSingle(resource => resource.Name == "azurerm_resource_group.unknown")
            .Which.Properties.Should().NotContainKey("tf.scheduled");
    }
}
