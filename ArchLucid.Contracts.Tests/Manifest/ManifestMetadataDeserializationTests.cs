using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Manifest;

[Trait("Category", "Unit")]
public sealed class ManifestMetadataDeserializationTests
{
    [Fact]
    public void Deserialize_null_decision_trace_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "manifestVersion": "v1",
              "decisionTraceIds": null
            }
            """;

        ManifestMetadata metadata = JsonSerializer.Deserialize<ManifestMetadata>(json, ContractJson.Default)!;

        metadata.DecisionTraceIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Required_fields_match_the_golden_manifest_metadata_schema()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web);
        JsonTypeInfo metadata = new DefaultJsonTypeInfoResolver().GetTypeInfo(typeof(ManifestMetadata), options);

        string[] requiredFields = metadata.Properties
            .Where(property => property.AttributeProvider?.IsDefined(typeof(RequiredAttribute), inherit: true) == true)
            .Select(property => property.Name)
            .ToArray();

        requiredFields.Should().BeEquivalentTo(new[] { "manifestVersion", "createdUtc" });
    }
}
