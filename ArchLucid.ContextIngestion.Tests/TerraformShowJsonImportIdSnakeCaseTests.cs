using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class TerraformShowJsonImportIdSnakeCaseTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut =
        new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);

    [Fact]
    public async Task ParseAsync_snake_case_import_id_maps_tf_import_id_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "import-id-snake.json",
            Format = "terraform-show-json",
            DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","import_id":"id-123","mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);

        objects.Should().ContainSingle();
        objects[0].Properties["tf.import_id"].Should().Be("id-123");
    }

    [Fact]
    public async Task ParseAsync_prefers_explicit_import_id_and_trims_surrounding_whitespace_but_preserves_localized_characters()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "import-id-precedence.json",
            Format = "terraform-show-json",
            DeclarationId = "import-id-precedence",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [{
                              "type": "azurerm_resource_group",
                              "name": "main",
                              "mode": "managed",
                              "provider_name": "registry.terraform.io/hashicorp/azurerm",
                              "importId": "stale-compatibility-id",
                              "import_id": "\u2003東京\uD83D\uDE80/Case-A\u00a0",
                              "values": { "name": "rg-a" }
                            }]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject resource = objects.Should().ContainSingle().Subject;
        resource.Properties.Should().ContainKey("tf.import_id");
        resource.Properties["tf.import_id"].Should().Be("東京🚀/Case-A");
    }
}
