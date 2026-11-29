using System.Text.Json;

using ArchLucid.Application.Import;
using ArchLucid.Contracts.Requests;

namespace ArchLucid.Application.Tests.Import;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TomlRequestDeserializerTests
{
    [Theory]
    [InlineData("system_name", "systemName")]
    [InlineData("SystemName", "systemname")]
    public void Deserialize_rejects_multiple_keys_for_the_same_request_property(string first, string second)
    {
        string input = $"{first} = \"Inventory\"\n{second} = \"Operations\"";

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => TomlRequestDeserializer.Deserialize(input));

        Assert.Contains("same request field", exception.Message);
    }

    [Theory]
    [InlineData("system_name")]
    [InlineData("SystemName")]
    [InlineData("systemName")]
    public void Deserialize_accepts_an_unambiguous_property_alias(string key)
    {
        ArchitectureRequest request = TomlRequestDeserializer.Deserialize(
            $"{key} = \"Inventory\"\nconstraints = [\"Use managed storage\"]");

        Assert.Equal("Inventory", request.SystemName);
        Assert.Equal("Use managed storage", Assert.Single(request.Constraints));
    }

    [Fact]
    public void Deserialize_still_rejects_an_unknown_property()
    {
        Assert.Throws<JsonException>(() => TomlRequestDeserializer.Deserialize("not_a_request_field = \"Value\""));
    }
}
