using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PreCommitGateResultDeserializationTests
{
    [Fact]
    public void Deserialize_null_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "blocked": true,
              "reason": "policy",
              "blockingFindingIds": null,
              "policyPackId": "pack-1",
              "minimumBlockingSeverity": 2,
              "warnOnly": false,
              "warnings": null,
              "blockExplanation": null
            }
            """;

        PreCommitGateResult result =
            JsonSerializer.Deserialize<PreCommitGateResult>(json, ContractJson.Default)!;

        result.BlockingFindingIds.Should().NotBeNull().And.BeEmpty();
        result.Warnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "blocked": false,
              "reason": "",
              "policyPackId": "pack-1",
              "minimumBlockingSeverity": 3,
              "warnOnly": true
            }
            """;

        PreCommitGateResult result =
            JsonSerializer.Deserialize<PreCommitGateResult>(json, ContractJson.Default)!;

        result.BlockingFindingIds.Should().NotBeNull().And.BeEmpty();
        result.Warnings.Should().NotBeNull().And.BeEmpty();
        result.WarnOnly.Should().BeTrue();
    }

    [Fact]
    public void Deserialize_populated_blocking_ids_and_warnings_round_trip()
    {
        const string json = """
            {
              "blocked": true,
              "reason": "severity",
              "blockingFindingIds": [ "fnd-1", "fnd-2" ],
              "policyPackId": "pack-2",
              "minimumBlockingSeverity": 4,
              "warnOnly": false,
              "warnings": [ "Pack drift detected" ],
              "blockExplanation": "Critical findings remain open"
            }
            """;

        PreCommitGateResult result =
            JsonSerializer.Deserialize<PreCommitGateResult>(json, ContractJson.Default)!;

        result.BlockingFindingIds.Should().Equal("fnd-1", "fnd-2");
        result.Warnings.Should().ContainSingle().Which.Should().Be("Pack drift detected");
        result.BlockExplanation.Should().Be("Critical findings remain open");
    }
}
