using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Alerts.Simulation;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class RuleCandidateComparisonResultDeserializationTests
{
    private const string PopulatedJson = """
        {
          "candidateA": {
            "ruleKind": "threshold",
            "simulatedUtc": "2026-12-09T22:15:00Z",
            "evaluatedRunCount": 4,
            "matchedCount": 2,
            "wouldCreateCount": 1,
            "wouldSuppressCount": 1,
            "summaryNotes": ["a-matched"]
          },
          "candidateB": {
            "ruleKind": "suppression",
            "simulatedUtc": "2026-12-09T22:16:00Z",
            "evaluatedRunCount": 4,
            "matchedCount": 0,
            "wouldCreateCount": 0,
            "wouldSuppressCount": 0
          },
          "summaryNotes": [
            "a creates one",
            "b creates none"
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_summary_notes_yields_empty_list_not_null()
    {
        const string json = """
            {
              "summaryNotes": null
            }
            """;

        RuleCandidateComparisonResult? result =
            JsonSerializer.Deserialize<RuleCandidateComparisonResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.SummaryNotes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_leaves_candidates_null_and_notes_empty()
    {
        const string json = "{}";

        RuleCandidateComparisonResult? result =
            JsonSerializer.Deserialize<RuleCandidateComparisonResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        // Candidate properties are initialized to null, so an omitted payload does not invent simulations.
        result!.CandidateA.Should().BeNull();
        result.CandidateB.Should().BeNull();
        result.SummaryNotes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_candidate_counts_and_summary_order()
    {
        RuleCandidateComparisonResult? result =
            JsonSerializer.Deserialize<RuleCandidateComparisonResult>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.SummaryNotes.Should().Equal("a creates one", "b creates none");
        AssertCandidate(result.CandidateA, "threshold", 4, 2, 1, 1, "2026-12-09T22:15:00Z", "a-matched");
        AssertCandidate(result.CandidateB, "suppression", 4, 0, 0, 0, "2026-12-09T22:16:00Z");
    }

    [Fact]
    public void Deserialize_round_trips_candidates_and_summary_notes()
    {
        RuleCandidateComparisonResult? result =
            JsonSerializer.Deserialize<RuleCandidateComparisonResult>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        RuleCandidateComparisonResult? restored =
            JsonSerializer.Deserialize<RuleCandidateComparisonResult>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.SummaryNotes.Should().Equal(result!.SummaryNotes);
        restored.CandidateA.RuleKind.Should().Be(result.CandidateA.RuleKind);
        restored.CandidateA.SimulatedUtc.Should().Be(result.CandidateA.SimulatedUtc);
        restored.CandidateA.WouldCreateCount.Should().Be(result.CandidateA.WouldCreateCount);
        restored.CandidateA.SummaryNotes.Should().Equal(result.CandidateA.SummaryNotes);
        restored.CandidateA.Outcomes.Should().BeEmpty();
        restored.CandidateB.RuleKind.Should().Be(result.CandidateB.RuleKind);
        restored.CandidateB.MatchedCount.Should().Be(result.CandidateB.MatchedCount);
        restored.CandidateB.Outcomes.Should().BeEmpty();
    }

    private static void AssertCandidate(
        RuleSimulationResult candidate,
        string ruleKind,
        int evaluatedRunCount,
        int matchedCount,
        int wouldCreateCount,
        int wouldSuppressCount,
        string simulatedUtc,
        string? note = null)
    {
        candidate.Should().NotBeNull();
        candidate.RuleKind.Should().Be(ruleKind);
        candidate.EvaluatedRunCount.Should().Be(evaluatedRunCount);
        candidate.MatchedCount.Should().Be(matchedCount);
        candidate.WouldCreateCount.Should().Be(wouldCreateCount);
        candidate.WouldSuppressCount.Should().Be(wouldSuppressCount);
        candidate.SimulatedUtc.Should().Be(ParseUtc(simulatedUtc));
        candidate.Outcomes.Should().NotBeNull().And.BeEmpty();

        if (note is null)
        {
            candidate.SummaryNotes.Should().BeEmpty();
            return;
        }

        candidate.SummaryNotes.Should().Equal(note);
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
