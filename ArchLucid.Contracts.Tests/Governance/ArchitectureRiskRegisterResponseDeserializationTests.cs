using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ArchitectureRiskRegisterResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_entries_yields_empty_list_not_null()
    {
        const string json = """
            {
              "entries": null
            }
            """;

        ArchitectureRiskRegisterResponse response =
            JsonSerializer.Deserialize<ArchitectureRiskRegisterResponse>(json, ContractJson.Default)!;

        response.Entries.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_entries_yields_empty_list_not_null()
    {
        const string json = """
            {
            }
            """;

        ArchitectureRiskRegisterResponse response =
            JsonSerializer.Deserialize<ArchitectureRiskRegisterResponse>(json, ContractJson.Default)!;

        response.Entries.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_entry_preserves_human_review_and_assignment_fields()
    {
        const string json = """
            {
              "entries": [
                {
                  "findingId": "fnd-001",
                  "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "manifestId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                  "title": "Public storage endpoint",
                  "severity": "high",
                  "category": "data-protection",
                  "statusLabel": "Open",
                  "assignedToUserId": "operator-1",
                  "humanReviewStatus": "Pending",
                  "humanReviewStatusStored": true,
                  "isStale": false,
                  "agingDays": 3,
                  "evidenceHref": "/reviews/runs/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
                }
              ]
            }
            """;

        ArchitectureRiskRegisterResponse response =
            JsonSerializer.Deserialize<ArchitectureRiskRegisterResponse>(json, ContractJson.Default)!;

        var entry = response.Entries.Should().ContainSingle().Which;
        entry.FindingId.Should().Be("fnd-001");
        entry.AssignedToUserId.Should().Be("operator-1");
        entry.HumanReviewStatusStored.Should().BeTrue();
        entry.EvidenceHref.Should().Contain("runs");
    }
}
