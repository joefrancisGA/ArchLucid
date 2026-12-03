using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonCommentTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_comment_maps_tf_comment_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "comment.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","comment":"shared services","mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Properties["tf.comment"].Should().Be("shared services");
    }

    [Fact]
    public async Task ParseAsync_trims_comment_without_losing_localized_text()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "comment-localized.json",
            Format = "terraform-show-json",
            DeclarationId = "comment-localized",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [{
                              "type": "azurerm_resource_group",
                              "name": "main",
                              "mode": "managed",
                              "provider_name": "registry.terraform.io/hashicorp/azurerm",
                              "comment": "\u2003東京\uD83D\uDE80 résumé\u00a0",
                              "values": { "name": "rg-a" }
                            }]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);
 
        CanonicalObject resource = objects.Should().ContainSingle().Subject;
        resource.Properties.Should().ContainKey("tf.comment").WhoseValue.Should().Be("東京🚀 résumé");
    }
 }
