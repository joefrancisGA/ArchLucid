using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.Integration;

namespace ArchLucid.Core.Tests.Integration;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class IntegrationEventJsonTests
{
    [Fact]
    public void Options_are_read_only_before_the_first_event_is_serialized()
    {
        // Other tests may already have caused System.Text.Json to freeze the default-context instance.
        AssemblyLoadContext context = new("FreshIntegrationEventJson", isCollectible: true);
        try
        {
            Type productionType = typeof(IntegrationEventJson);
            Assembly isolatedAssembly = context.LoadFromAssemblyPath(productionType.Assembly.Location);
            Type isolatedType = isolatedAssembly.GetType(productionType.FullName!, throwOnError: true)!;
            object? value = isolatedType.GetProperty(nameof(IntegrationEventJson.Options))!.GetValue(null);
            JsonSerializerOptions options = Assert.IsType<JsonSerializerOptions>(value);

            Assert.True(options.IsReadOnly);
        }
        finally
        {
            context.Unload();
        }
    }

    [Fact]
    public void Options_preserve_camel_case_null_omission_and_round_trip()
    {
        TestIntegrationPayload payload = new(1, null);
        byte[] utf8 = JsonSerializer.SerializeToUtf8Bytes(payload, IntegrationEventJson.Options);

        Assert.Equal("{\"schemaVersion\":1}", Encoding.UTF8.GetString(utf8));
        Assert.Equal(payload, JsonSerializer.Deserialize<TestIntegrationPayload>(utf8, IntegrationEventJson.Options));
    }

    public sealed record TestIntegrationPayload(int SchemaVersion, string? OptionalNote);
}
