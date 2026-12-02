using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Common;

namespace ArchLucid.Contracts.Tests.Common;

[Trait("Category", "Unit")]
public sealed class CommonEnumJsonConverterWriteTests
{
    [Theory]
    [InlineData(typeof(AgentTaskStatus), typeof(AgentTaskStatusJsonConverter))]
    [InlineData(typeof(ArchitectureRunStatus), typeof(ArchitectureRunStatusJsonConverter))]
    [InlineData(typeof(CloudProvider), typeof(CloudProviderJsonConverter))]
    [InlineData(typeof(DatastoreType), typeof(DatastoreTypeJsonConverter))]
    [InlineData(typeof(RelationshipType), typeof(RelationshipTypeJsonConverter))]
    [InlineData(typeof(RuntimePlatform), typeof(RuntimePlatformJsonConverter))]
    [InlineData(typeof(ServiceType), typeof(ServiceTypeJsonConverter))]
    [InlineData(typeof(StructuralExecutionMode), typeof(StructuralExecutionModeJsonConverter))]
    public void Write_round_trips_defined_values_and_rejects_undefined_values(
        Type enumType,
        Type converterType)
    {
        JsonSerializerOptions options = new()
        {
            Converters = { (JsonConverter)Activator.CreateInstance(converterType)! },
        };

        foreach (object defined in Enum.GetValues(enumType))
        {
            string json = JsonSerializer.Serialize(defined, enumType, options);

            Assert.Equal($"\"{defined}\"", json);
            Assert.Equal(defined, JsonSerializer.Deserialize(json, enumType, options));
        }

        object undefined = Enum.ToObject(enumType, 99);
        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(undefined, enumType, options));
    }
}
