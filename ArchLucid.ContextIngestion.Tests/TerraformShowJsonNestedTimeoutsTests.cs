using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonNestedTimeoutsTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_nested_timeouts_maps_tf_timeouts_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "nested-timeouts.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","timeouts":{"create":"30m","delete":"45m"},"mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Properties["tf.timeouts"].Should().Be("create=30m|delete=45m");
    }

    [Fact]
    public async Task ParseAsync_nested_timeouts_preserves_all_four_operation_durations()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "operation-timeouts.json",
            Format = "terraform-show-json",
            DeclarationId = "all-operation-timeouts",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [{
                              "type": "azurerm_resource_group",
                              "name": "main",
                              "mode": "managed",
                              "provider_name": "registry.terraform.io/hashicorp/azurerm",
                              "timeouts": { "update": "20m", "read": "5m", "delete": "45m", "create": "30m" },
                              "values": { "name": "rg-a" }
                            }]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject resource = objects.Should().ContainSingle().Subject;
        resource.Properties["tf.timeouts"].Should().Be("create=30m|delete=45m|read=5m|update=20m");
    }
}
