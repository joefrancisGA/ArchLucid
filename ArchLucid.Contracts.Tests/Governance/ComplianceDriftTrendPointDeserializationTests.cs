using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ComplianceDriftTrendPointDeserializationTests
{
    [Fact]
    public void Deserialize_null_changes_by_type_yields_empty_dictionary_not_null()
    {
        const string json = """
            {
              "bucketUtc": "2026-10-29T12:00:00Z",
              "changeCount": 0,
              "changesByType": null,
              "openFindingsCount": 0,
              "resolvedFindingsCount": 0
            }
            """;

        ComplianceDriftTrendPoint? point =
            JsonSerializer.Deserialize<ComplianceDriftTrendPoint>(json, ContractJson.CamelCaseCompact);

        point.Should().NotBeNull();
        point!.ChangesByType.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_changes_by_type_with_default_serializer_yields_empty_dictionary()
    {
        const string json = """
            {
              "bucketUtc": "2026-10-29T12:00:00Z",
              "changeCount": 2,
              "changesByType": null,
              "openFindingsCount": 1,
              "resolvedFindingsCount": 0
            }
            """;

        ComplianceDriftTrendPoint? point =
            JsonSerializer.Deserialize<ComplianceDriftTrendPoint>(json, ContractJson.Default);

        point.Should().NotBeNull();
        point!.ChangesByType.Should().NotBeNull().And.BeEmpty();
        point.ChangeCount.Should().Be(2);
    }

    [Fact]
    public void Deserialize_omitted_changes_by_type_preserves_counts_and_dictionary_entries()
    {
        const string json = """
            {
              "bucketUtc": "2026-11-01T00:00:00Z",
              "changeCount": 3,
              "changesByType": {
                "AssignmentChanged": 2,
                "PackPublished": 1
              },
              "openFindingsCount": 5,
              "resolvedFindingsCount": 2
            }
            """;

        ComplianceDriftTrendPoint? point =
            JsonSerializer.Deserialize<ComplianceDriftTrendPoint>(json, ContractJson.Default);

        point.Should().NotBeNull();
        point!.ChangesByType.Should().ContainKey("AssignmentChanged").WhoseValue.Should().Be(2);
        point.ResolvedFindingsCount.Should().Be(2);
    }
}
