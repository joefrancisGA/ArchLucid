using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Posture;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ArchitecturePostureSummaryDeserializationTests
{
    [Fact]
    public void Deserialize_null_pillars_yields_empty_list_not_null()
    {
        const string json = """
            {
              "pillars": null
            }
            """;

        ArchitecturePostureSummary? result =
            JsonSerializer.Deserialize<ArchitecturePostureSummary>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Pillars.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_review_integrity_yields_non_null_aggregate_not_null()
    {
        const string json = """
            {
              "reviewIntegrity": null
            }
            """;

        ArchitecturePostureSummary? result =
            JsonSerializer.Deserialize<ArchitecturePostureSummary>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.ReviewIntegrity.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_omitted_pillars_yields_empty_list_not_null()
    {
        const string json = """
            {
              "uncategorizedCount": 0,
              "isDegraded": false
            }
            """;

        ArchitecturePostureSummary? result =
            JsonSerializer.Deserialize<ArchitecturePostureSummary>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Pillars.Should().NotBeNull().And.BeEmpty();
        result.ReviewIntegrity.Should().NotBeNull();

        // When the JSON omits reviewIntegrity, the aggregate should be present with default counts.
        result.ReviewIntegrity.CriticalCount.Should().Be(0);
        result.ReviewIntegrity.ErrorCount.Should().Be(0);
        result.ReviewIntegrity.WarningCount.Should().Be(0);
        result.ReviewIntegrity.InfoCount.Should().Be(0);
    }

    [Fact]
    public void Deserialize_headline_fields_and_pillar_rows_are_mapped()
    {
        const string json = """
            {
              "uncategorizedCount": 2,
              "primaryPillarKey": "security",
              "latestSnapshotCreatedUtc": "2026-02-01T18:30:00Z",
              "isDegraded": true,
              "reviewIntegrity": {
                "criticalCount": 1,
                "errorCount": 0,
                "warningCount": 3,
                "infoCount": 0
              },
              "pillars": [
                {
                  "pillarKey": "security",
                  "displayName": "Security",
                  "displayOrder": 1,
                  "examination": { "state": 0 }
                }
              ]
            }
            """;

        ArchitecturePostureSummary? result =
            JsonSerializer.Deserialize<ArchitecturePostureSummary>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.UncategorizedCount.Should().Be(2);
        result.PrimaryPillarKey.Should().Be("security");
        result.IsDegraded.Should().BeTrue();
        result.LatestSnapshotCreatedUtc.Should().Be(new DateTimeOffset(2026, 2, 1, 18, 30, 0, TimeSpan.Zero));
        result.ReviewIntegrity.CriticalCount.Should().Be(1);
        result.ReviewIntegrity.WarningCount.Should().Be(3);
        result.Pillars.Should().ContainSingle();
        result.Pillars[0].PillarKey.Should().Be("security");
        result.Pillars[0].DisplayName.Should().Be("Security");
        result.Pillars[0].Examination.Should().NotBeNull();
    }
}
