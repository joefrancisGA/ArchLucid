using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonCountSuffixTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_count_appends_numeric_suffix_to_name()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "count-suffix.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","count":2,"mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Name.Should().Be("azurerm_resource_group.main[2]");
    }

    [Fact]
    public async Task ParseAsync_uses_explicit_zero_index_over_count_fallback()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "explicit-zero-index.json",
            Format = "terraform-show-json",
            DeclarationId = "explicit-zero-index",
            Content = """
                      {
                        "values": {
                          "root_module": {
                            "resources": [{
                              "type": "azurerm_resource_group",
                              "name": "main",
                              "mode": "managed",
                              "provider_name": "registry.terraform.io/hashicorp/azurerm",
                              "index": 0,
                              "count": 2,
                              "values": { "name": "rg-a" }
                            }]
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject resource = objects.Should().ContainSingle().Subject;
        resource.Name.Should().Be("azurerm_resource_group.main[0]");
    }
}
