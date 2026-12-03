using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonInt64IndexTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_int64_index_appends_numeric_suffix()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "int64-index.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","index":3000000000,"mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Name.Should().Be("azurerm_resource_group.main[3000000000]");
    }

    [Fact]
    public async Task ParseAsync_preserves_adjacent_int64_indices_above_double_precision_boundary()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "int64-index-precision.json",
            Format = "terraform-show-json",
            DeclarationId = "int64-index-precision",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [
                              {
                                "type": "azurerm_resource_group",
                                "name": "main",
                                "mode": "managed",
                                "provider_name": "registry.terraform.io/hashicorp/azurerm",
                                "index": 9007199254740992,
                                "values": { "name": "rg-a" }
                              },
                              {
                                "type": "azurerm_resource_group",
                                "name": "main",
                                "mode": "managed",
                                "provider_name": "registry.terraform.io/hashicorp/azurerm",
                                "index": 9007199254740993,
                                "values": { "name": "rg-b" }
                              }
                            ]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        objects.Select(static resource => resource.Name).Should().BeEquivalentTo(
            new[]
            {
                "azurerm_resource_group.main[9007199254740992]",
                "azurerm_resource_group.main[9007199254740993]"
            });
    }
}
