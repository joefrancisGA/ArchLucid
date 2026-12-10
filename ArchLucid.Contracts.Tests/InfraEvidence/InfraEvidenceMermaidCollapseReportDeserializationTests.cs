using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceMermaidCollapseReportDeserializationTests
{
    private const string PopulatedJson = """
        {
          "entries": [
            {
              "kind": "duplicate-node",
              "cloudResourceId": "11111111-1111-1111-1111-111111111111",
              "nodeId": "n-1",
              "reason": "collapsed duplicate"
            },
            {
              "kind": "budget",
              "reason": "over node budget"
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_entries_yields_empty_list_not_null()
    {
        const string json = """
            {
              "entries": null
            }
            """;

        InfraEvidenceMermaidCollapseReport? report =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCollapseReport>(json, ContractJson.Default);

        report.Should().NotBeNull();
        report!.Entries.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_entries()
    {
        const string json = "{}";

        InfraEvidenceMermaidCollapseReport? report =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCollapseReport>(json, ContractJson.Default);

        report.Should().NotBeNull();
        report!.Entries.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_entry_order()
    {
        InfraEvidenceMermaidCollapseReport? report =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCollapseReport>(PopulatedJson, ContractJson.Default);

        report.Should().NotBeNull();
        AssertPopulatedReport(report!);
    }

    [Fact]
    public void Deserialize_round_trips_entries()
    {
        InfraEvidenceMermaidCollapseReport? report =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCollapseReport>(PopulatedJson, ContractJson.Default);

        report.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(report, ContractJson.Default);
        InfraEvidenceMermaidCollapseReport? restored =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCollapseReport>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedReport(restored!);
        restored.Entries.Should().Equal(report!.Entries, EntryEquals);
    }

    private static void AssertPopulatedReport(InfraEvidenceMermaidCollapseReport report)
    {
        report.Entries.Should().HaveCount(2);
        AssertEntry(
            report.Entries[0],
            "duplicate-node",
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "n-1",
            "collapsed duplicate");
        // Omitted nullable cloud resource id and node id stay null.
        AssertEntry(report.Entries[1], "budget", null, null, "over node budget");
    }

    private static void AssertEntry(
        InfraEvidenceMermaidCollapseEntry entry,
        string kind,
        Guid? cloudResourceId,
        string? nodeId,
        string reason)
    {
        entry.Kind.Should().Be(kind);
        entry.CloudResourceId.Should().Be(cloudResourceId);
        entry.NodeId.Should().Be(nodeId);
        entry.Reason.Should().Be(reason);
    }

    private static bool EntryEquals(
        InfraEvidenceMermaidCollapseEntry left,
        InfraEvidenceMermaidCollapseEntry right)
    {
        return left.Kind == right.Kind
            && left.CloudResourceId == right.CloudResourceId
            && left.NodeId == right.NodeId
            && left.Reason == right.Reason;
    }
}
