using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PolicyPackSchemaKeyNodeDeserializationTests
{
    [Fact]
    public void Deserialize_null_children_yields_empty_list_not_null()
    {
        const string json = """
            {
              "children": null
            }
            """;

        PolicyPackSchemaKeyNode? result =
            JsonSerializer.Deserialize<PolicyPackSchemaKeyNode>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Children.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_children_yields_empty_list_not_null()
    {
        const string json = """
            {
              "name": "thresholds",
              "jsonType": "object",
              "allowsCustomKeys": false
            }
            """;

        PolicyPackSchemaKeyNode? result =
            JsonSerializer.Deserialize<PolicyPackSchemaKeyNode>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Name.Should().Be("thresholds");
        result.Children.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_nested_schema_key_tree()
    {
        const string json = """
            {
              "name": "root",
              "jsonType": "object",
              "valueType": null,
              "valueFormat": null,
              "allowsCustomKeys": true,
              "description": "Pack thresholds",
              "children": [
                {
                  "name": "maxCriticalFindings",
                  "jsonType": "integer",
                  "valueType": "number",
                  "allowsCustomKeys": false,
                  "children": []
                }
              ]
            }
            """;

        PolicyPackSchemaKeyNode? result =
            JsonSerializer.Deserialize<PolicyPackSchemaKeyNode>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.AllowsCustomKeys.Should().BeTrue();
        result.Description.Should().Be("Pack thresholds");
        result.Children.Should().ContainSingle();
        result.Children[0].Name.Should().Be("maxCriticalFindings");
        result.Children[0].JsonType.Should().Be("integer");
        result.Children[0].Children.Should().BeEmpty();
    }
}
