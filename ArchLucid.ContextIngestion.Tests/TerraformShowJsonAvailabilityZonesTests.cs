using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonAvailabilityZonesTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_availability_zones_maps_tf_availability_zones_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "availability_zones.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","availability_zones":["eastus-1"],"mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Properties["tf.availability_zones"].Should().Be("eastus-1");
    }

    [Fact]
    public async Task ParseAsync_availability_zones_emit_normalized_stable_order()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "availability-zones-order.json",
            Format = "terraform-show-json",
            DeclarationId = "availability-zones-order",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [{
                              "type": "azurerm_resource_group",
                              "name": "main",
                              "mode": "managed",
                              "provider_name": "registry.terraform.io/hashicorp/azurerm",
                              "availability_zones": ["ZONE-B", "\u2003Zone-A\u2003"],
                              "values": { "name": "rg-a" }
                            }]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject resource = objects.Should().ContainSingle().Subject;
        resource.Properties.Should().Contain("tf.availability_zones", "zone-a|zone-b");
    }
}
