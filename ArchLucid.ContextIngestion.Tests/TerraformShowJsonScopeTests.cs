using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
namespace ArchLucid.ContextIngestion.Tests;
[Trait("Category", "Unit")]
public sealed class TerraformShowJsonScopeTests
{
    private readonly TerraformShowJsonInfrastructureDeclarationParser _sut = new(NullLogger<TerraformShowJsonInfrastructureDeclarationParser>.Instance);
    [Fact]
    public async Task ParseAsync_scope_maps_tf_scope_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "scope.json", Format = "terraform-show-json", DeclarationId = "d1",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","scope":"regional","mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}"""
        };
        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);
        objects.Should().ContainSingle();
        objects[0].Properties["tf.scope"].Should().Be("regional");
    }

    [Fact]
    public async Task ParseAsync_omits_tf_scope_when_resource_has_no_scope_property()
    {
        InfrastructureDeclarationReference decl = new()
        {
            Name = "no-scope.json",
            Format = "terraform-show-json",
            DeclarationId = "d2",
            Content = """{"values":{"root_module":{"resources":[{"type":"azurerm_resource_group","name":"main","mode":"managed","provider_name":"registry.terraform.io/hashicorp/azurerm","values":{"name":"rg-a"}}]}}}""",
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(decl, CancellationToken.None);

        objects.Should().ContainSingle();
        objects[0].Properties.Should().NotContainKey("tf.scope");
    }
}
