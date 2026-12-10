using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Exports;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Exports;

[Trait("Category", "Unit")]
public sealed class SponsorReviewPacketPortfolioSignalsDeserializationTests
{
    private const string PopulatedJson = """
        {
          "resolvedFindingsCount30Days": 4,
          "newlyDiscoveredFindingsCount30Days": 2,
          "staleRiskCount": 1,
          "expiringWaiversCount14Days": 3,
          "nextActions": [
            "renew waiver",
            "close stale risk"
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_next_actions_yields_empty_list_not_null()
    {
        const string json = """
            {
              "nextActions": null
            }
            """;

        SponsorReviewPacketPortfolioSignals? result =
            JsonSerializer.Deserialize<SponsorReviewPacketPortfolioSignals>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.NextActions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_zero_counts_and_empty_actions()
    {
        const string json = "{}";

        SponsorReviewPacketPortfolioSignals? result =
            JsonSerializer.Deserialize<SponsorReviewPacketPortfolioSignals>(json, ContractJson.Default);

        result.Should().NotBeNull();
        // Omitted JSON numbers stay at the CLR default of zero.
        result!.ResolvedFindingsCount30Days.Should().Be(0);
        result.NewlyDiscoveredFindingsCount30Days.Should().Be(0);
        result.StaleRiskCount.Should().Be(0);
        result.ExpiringWaiversCount14Days.Should().Be(0);
        result.NextActions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_counts_and_next_action_order()
    {
        SponsorReviewPacketPortfolioSignals? result =
            JsonSerializer.Deserialize<SponsorReviewPacketPortfolioSignals>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ResolvedFindingsCount30Days.Should().Be(4);
        result.NewlyDiscoveredFindingsCount30Days.Should().Be(2);
        result.StaleRiskCount.Should().Be(1);
        result.ExpiringWaiversCount14Days.Should().Be(3);
        result.NextActions.Should().Equal("renew waiver", "close stale risk");
    }

    [Fact]
    public void Deserialize_round_trips_counts_and_next_actions()
    {
        SponsorReviewPacketPortfolioSignals? result =
            JsonSerializer.Deserialize<SponsorReviewPacketPortfolioSignals>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        SponsorReviewPacketPortfolioSignals? restored =
            JsonSerializer.Deserialize<SponsorReviewPacketPortfolioSignals>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.ResolvedFindingsCount30Days.Should().Be(result!.ResolvedFindingsCount30Days);
        restored.NewlyDiscoveredFindingsCount30Days.Should().Be(result.NewlyDiscoveredFindingsCount30Days);
        restored.StaleRiskCount.Should().Be(result.StaleRiskCount);
        restored.ExpiringWaiversCount14Days.Should().Be(result.ExpiringWaiversCount14Days);
        restored.NextActions.Should().Equal(result.NextActions);
    }
}
