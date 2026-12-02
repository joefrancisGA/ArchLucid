using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Manifest;

[Trait("Category", "Unit")]
public sealed class GoldenManifestDeserializationTests
{
    [Fact]
    public void Deserialize_null_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "runId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
              "systemName": "demo",
              "services": null,
              "datastores": null,
              "relationships": null,
              "governance": {},
              "metadata": { "manifestVersion": "v1" }
            }
            """;

        GoldenManifest manifest = JsonSerializer.Deserialize<GoldenManifest>(json, ContractJson.Default)!;

        manifest.Services.Should().NotBeNull().And.BeEmpty();
        manifest.Datastores.Should().NotBeNull().And.BeEmpty();
        manifest.Relationships.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_nested_manifest_objects_yields_non_null_defaults()
    {
        const string json = """
            {
              "runId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
              "systemName": "demo",
              "governance": null,
              "metadata": null,
              "diagramSemantics": null
            }
            """;

        GoldenManifest? manifest =
            JsonSerializer.Deserialize<GoldenManifest>(json, ContractJson.Default);

        manifest.Should().NotBeNull();
        manifest!.Governance.Should().NotBeNull();
        manifest.Metadata.Should().NotBeNull();
        manifest.DiagramSemantics.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_manifest_preserves_parent_and_contributing_decision_traces()
    {
        const string json = """
            {
              "runId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
              "systemName": "Orders",
              "metadata": {
                "manifestVersion": "v2",
                "parentManifestVersion": "v1",
                "changeDescription": "Add restore evidence",
                "decisionTraceIds": [
                  "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                  "cccccccccccccccccccccccccccccccc"
                ],
                "createdUtc": "2026-10-15T12:30:00Z"
              }
            }
            """;

        GoldenManifest manifest = JsonSerializer.Deserialize<GoldenManifest>(json, ContractJson.Default)!;

        manifest.RunId.Should().Be("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
        manifest.Metadata.ManifestVersion.Should().Be("v2");
        manifest.Metadata.ParentManifestVersion.Should().Be("v1");
        manifest.Metadata.ChangeDescription.Should().Be("Add restore evidence");
        manifest.Metadata.DecisionTraceIds.Should().BeEquivalentTo(new[]
        {
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            "cccccccccccccccccccccccccccccccc"
        });
        manifest.Metadata.CreatedUtc.Should().Be(new DateTime(2026, 10, 15, 12, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Snapshot_fields_expose_required_annotations_to_OpenApi()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web);
        JsonTypeInfo jsonType = new DefaultJsonTypeInfoResolver().GetTypeInfo(typeof(GoldenManifest), options);

        string[] requiredFields = jsonType.Properties
            .Where(property => property.AttributeProvider?.IsDefined(typeof(RequiredAttribute), inherit: true) == true)
            .Select(property => property.Name)
            .ToArray();

        requiredFields.Should().BeEquivalentTo(new[]
        {
            "runId", "systemName", "services", "datastores", "relationships", "governance", "metadata"
        });
    }
}
