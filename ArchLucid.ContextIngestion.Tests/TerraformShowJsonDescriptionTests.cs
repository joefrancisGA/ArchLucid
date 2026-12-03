using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonDescriptionTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_description_maps_tf_description_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "description.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","description":"core workload","mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Properties["tf.description"].Should().Be("core workload");
    }

    [Fact]
    public async Task ParseAsync_description_preserves_multiscript_text()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "description-unicode.json",
            Format = "terraform-show-json",
            DeclarationId = "localized-description",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [{
                              "type": "azurerm_resource_group",
                              "name": "main",
                              "description": "  東京\uD83D\uDE80 résumé  ",
                              "mode": "managed",
                              "provider_name": "registry.terraform.io/hashicorp/azurerm",
                              "values": { "name": "example" }
                            }]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject resource = objects.Should().ContainSingle().Subject;
        resource.Properties["tf.description"].Should().Be("東京🚀 résumé");
    }
}
