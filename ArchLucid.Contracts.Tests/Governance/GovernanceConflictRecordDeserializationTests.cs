using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Resolution;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceConflictRecordDeserializationTests
{
    [Fact]
    public void Deserialize_null_candidates_yields_empty_list_not_null()
    {
        const string json = """
            {
              "candidates": null
            }
            """;

        GovernanceConflictRecord? result =
            JsonSerializer.Deserialize<GovernanceConflictRecord>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Candidates.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_candidates_yields_empty_list_not_null()
    {
        const string json = """
            {
              "itemType": "threshold",
              "itemKey": "maxErrors",
              "conflictType": "incompatibleValues",
              "description": "Two packs disagree on the error cap."
            }
            """;

        GovernanceConflictRecord? result =
            JsonSerializer.Deserialize<GovernanceConflictRecord>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Candidates.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_conflict_fields_and_candidate_rows()
    {
        const string json = """
            {
              "itemType": "control",
              "itemKey": "encryption-at-rest",
              "conflictType": "overlappingAssignment",
              "description": "Workspace and tenant packs both assign this control.",
              "candidates": [
                {
                  "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "policyPackName": "Tenant baseline",
                  "version": "1.0.0",
                  "scopeLevel": "tenant",
                  "precedenceRank": 2,
                  "wasSelected": false,
                  "valueJson": "{\"required\":true}",
                  "assignmentId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                  "assignedUtc": "2026-04-01T00:00:00Z"
                }
              ]
            }
            """;

        GovernanceConflictRecord? result =
            JsonSerializer.Deserialize<GovernanceConflictRecord>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.ConflictType.Should().Be("overlappingAssignment");
        result.Description.Should().Contain("Workspace and tenant");
        result.Candidates.Should().ContainSingle();
        result.Candidates[0].PolicyPackName.Should().Be("Tenant baseline");
        result.Candidates[0].WasSelected.Should().BeFalse();
    }
}
