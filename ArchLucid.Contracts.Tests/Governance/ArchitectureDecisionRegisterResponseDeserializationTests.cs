using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ArchitectureDecisionRegisterResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_decisions_yields_empty_list_not_null()
    {
        const string json = """
            {
              "decisions": null
            }
            """;

        ArchitectureDecisionRegisterResponse response =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterResponse>(json, ContractJson.Default)!;

        response.Decisions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_decisions_yields_empty_list_not_null()
    {
        const string json = """
            {
            }
            """;

        ArchitectureDecisionRegisterResponse response =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterResponse>(json, ContractJson.Default)!;

        response.Decisions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_nested_null_decision_lists_coalesce_to_empty()
    {
        const string json = """
            {
              "decisions": [
                {
                  "decisionId": "d-1",
                  "manifestId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "runId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                  "category": "security",
                  "title": "Segment API traffic",
                  "selectedOption": "private-endpoints",
                  "rationale": "Reduce public attack surface.",
                  "recordedAtUtc": "2026-01-15T12:00:00Z",
                  "supportingFindingIds": null,
                  "temporallyHeldSupportingFindingIds": null
                }
              ]
            }
            """;

        ArchitectureDecisionRegisterResponse response =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterResponse>(json, ContractJson.Default)!;

        var entry = response.Decisions.Should().ContainSingle().Which;
        entry.DecisionId.Should().Be("d-1");
        entry.SupportingFindingIds.Should().NotBeNull().And.BeEmpty();
        entry.TemporallyHeldSupportingFindingIds.Should().NotBeNull().And.BeEmpty();
    }
}
