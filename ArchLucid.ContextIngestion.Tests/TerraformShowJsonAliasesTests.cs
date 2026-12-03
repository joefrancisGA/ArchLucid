using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonAliasesTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_aliases_maps_tf_aliases_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "aliases.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","aliases":["peer"],"mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Properties["tf.aliases"].Should().Be("peer");
    }

    [Fact]
    public async Task ParseAsync_preserves_localized_scalar_alias()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "scalar-alias.json",
            Format = "terraform-show-json",
            DeclarationId = "scalar-alias",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [{
                              "type": "azurerm_resource_group",
                              "name": "main",
                              "mode": "managed",
                              "provider_name": "registry.terraform.io/hashicorp/azurerm",
                              "aliases": "\u2003東京\uD83D\uDE80 ÉQUIPE\u00a0",
                              "values": { "name": "rg-a" }
                            }]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject resource = objects.Should().ContainSingle().Subject;
        resource.Properties.Should().ContainKey("tf.aliases").WhoseValue.Should().Be("\u2003東京\uD83D\uDE80 ÉQUIPE\u00a0");
    }
}
