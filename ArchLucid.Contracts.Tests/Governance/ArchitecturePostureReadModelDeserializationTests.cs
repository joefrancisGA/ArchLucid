using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Posture;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ArchitecturePostureReadModelDeserializationTests
{
    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "pillarAggregates": null,
              "packAssignments": null
            }
            """;

        ArchitecturePostureReadModel? model =
            JsonSerializer.Deserialize<ArchitecturePostureReadModel>(json, ContractJson.Default);

        model.Should().NotBeNull();
        model!.PillarAggregates.Should().NotBeNull().And.BeEmpty();
        model.PackAssignments.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_review_integrity_yields_non_null_aggregate_not_null()
    {
        const string json = """
            {
              "reviewIntegrity": null
            }
            """;

        ArchitecturePostureReadModel? model =
            JsonSerializer.Deserialize<ArchitecturePostureReadModel>(json, ContractJson.Default);

        model.Should().NotBeNull();
        model!.ReviewIntegrity.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_omitted_lists_preserve_uncategorized_count_and_snapshot_time()
    {
        const string json = """
            {
              "uncategorizedCount": 4,
              "latestSnapshotCreatedUtc": "2026-08-15T18:30:00Z"
            }
            """;

        ArchitecturePostureReadModel? model =
            JsonSerializer.Deserialize<ArchitecturePostureReadModel>(json, ContractJson.Default);

        model.Should().NotBeNull();
        DateTimeOffset expectedSnapshot = DateTimeOffset.Parse(
            "2026-08-15T18:30:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        model!.UncategorizedCount.Should().Be(4);
        model.LatestSnapshotCreatedUtc.Should().Be(expectedSnapshot);
        model.PillarAggregates.Should().NotBeNull().And.BeEmpty();
        model.PackAssignments.Should().NotBeNull().And.BeEmpty();
        model.ReviewIntegrity.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_round_trips_pillar_aggregate_and_pack_assignment()
    {
        const string json = """
            {
              "uncategorizedCount": 1,
              "pillarAggregates": [
                {
                  "pillarKey": "security",
                  "criticalCount": 2,
                  "errorCount": 1,
                  "warningCount": 0,
                  "infoCount": 3,
                  "dispositionedCount": 1
                }
              ],
              "packAssignments": [
                {
                  "pillarKey": "security",
                  "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "policyPackName": "Baseline",
                  "policyPackVersion": "2.1.0",
                  "scopeLevel": "Project",
                  "isEnabled": true
                }
              ],
              "reviewIntegrity": {
                "criticalCount": 0,
                "warningCount": 1
              }
            }
            """;

        ArchitecturePostureReadModel? model =
            JsonSerializer.Deserialize<ArchitecturePostureReadModel>(json, ContractJson.Default);

        model.Should().NotBeNull();
        model!.PillarAggregates.Should().ContainSingle();
        model.PillarAggregates[0].PillarKey.Should().Be("security");
        model.PillarAggregates[0].CriticalCount.Should().Be(2);
        model.PackAssignments.Should().ContainSingle();
        model.PackAssignments[0].PolicyPackName.Should().Be("Baseline");
        model.PackAssignments[0].IsEnabled.Should().BeTrue();
        model.ReviewIntegrity.WarningCount.Should().Be(1);

        string roundTrip = JsonSerializer.Serialize(model, ContractJson.Default);
        ArchitecturePostureReadModel? restored =
            JsonSerializer.Deserialize<ArchitecturePostureReadModel>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.UncategorizedCount.Should().Be(1);
        restored.PillarAggregates.Should().ContainSingle();
        restored.PillarAggregates[0].InfoCount.Should().Be(3);
        restored.PackAssignments.Should().ContainSingle();
        restored.PackAssignments[0].PolicyPackVersion.Should().Be("2.1.0");
        restored.ReviewIntegrity.WarningCount.Should().Be(1);
    }
}