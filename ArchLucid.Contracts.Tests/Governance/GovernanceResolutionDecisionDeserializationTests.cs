using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Resolution;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceResolutionDecisionDeserializationTests
{
    [Fact]
    public void Deserialize_null_candidates_yields_empty_list_not_null()
    {
        const string json = """
            {
              "candidates": null
            }
            """;

        GovernanceResolutionDecision? result =
            JsonSerializer.Deserialize<GovernanceResolutionDecision>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Candidates.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_candidates_yields_empty_list_not_null()
    {
        const string json = """
            {
              "itemType": "finding",
              "itemKey": "max-critical",
              "winningPolicyPackId": "11111111-1111-1111-1111-111111111111",
              "winningPolicyPackName": "Baseline",
              "winningVersion": "1.0.0",
              "winningScopeLevel": "tenant",
              "resolutionReason": "highest-precedence"
            }
            """;

        GovernanceResolutionDecision? result =
            JsonSerializer.Deserialize<GovernanceResolutionDecision>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Candidates.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_winning_fields_and_candidate_rows()
    {
        const string json = """
            {
              "itemType": "threshold",
              "itemKey": "maxCriticalFindings",
              "winningPolicyPackId": "22222222-2222-2222-2222-222222222222",
              "winningPolicyPackName": "Enterprise",
              "winningVersion": "2.1.0",
              "winningScopeLevel": "workspace",
              "resolutionReason": "explicit-assignment",
              "candidates": [
                {
                  "policyPackId": "22222222-2222-2222-2222-222222222222",
                  "policyPackName": "Enterprise",
                  "version": "2.1.0",
                  "scopeLevel": "workspace",
                  "precedenceRank": 1,
                  "wasSelected": true,
                  "valueJson": "{\"max\":5}",
                  "assignmentId": "33333333-3333-3333-3333-333333333333",
                  "assignedUtc": "2026-01-15T12:00:00Z"
                }
              ]
            }
            """;

        GovernanceResolutionDecision? result =
            JsonSerializer.Deserialize<GovernanceResolutionDecision>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.ItemType.Should().Be("threshold");
        result.ItemKey.Should().Be("maxCriticalFindings");
        result.WinningPolicyPackId.Should().Be(Guid.Parse("22222222-2222-2222-2222-222222222222"));
        result.WinningPolicyPackName.Should().Be("Enterprise");
        result.ResolutionReason.Should().Be("explicit-assignment");
        result.Candidates.Should().ContainSingle();
        result.Candidates[0].WasSelected.Should().BeTrue();
        result.Candidates[0].PrecedenceRank.Should().Be(1);
        result.Candidates[0].ValueJson.Should().Be("{\"max\":5}");
        result.Candidates[0].AssignedUtc.Should().Be(DateTime.Parse("2026-01-15T12:00:00Z").ToUniversalTime());
    }
}
