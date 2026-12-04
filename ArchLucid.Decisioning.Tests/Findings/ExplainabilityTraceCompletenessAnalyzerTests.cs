using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Models;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ExplainabilityTraceCompletenessAnalyzerTests
{
    [Fact]
    public void AnalyzeFinding_fully_populated_trace_has_ratio_one()
    {
        Finding finding = new()
        {
            FindingId = "a",
            EngineType = "test",
            Trace = new ExplainabilityTrace
            {
                GraphNodeIdsExamined = ["n1"],
                RulesApplied = ["r1"],
                DecisionsTaken = ["d1"],
                AlternativePathsConsidered = ["alt"],
                Notes = ["note"],
                Citations = ["src:1"],
                ReasoningTrace = "Agent reasoning summary.",
            },
        };

        TraceCompletenessScore score = ExplainabilityTraceCompletenessAnalyzer.AnalyzeFinding(finding);

        score.PopulatedFieldCount.Should().Be(7);
        score.CompletenessRatio.Should().Be(1.0);
        score.HasGraphNodeIds.Should().BeTrue();
        score.HasRulesApplied.Should().BeTrue();
        score.HasDecisionsTaken.Should().BeTrue();
        score.HasAlternativePaths.Should().BeTrue();
        score.HasNotes.Should().BeTrue();
        score.HasCitations.Should().BeTrue();
        score.MissingTraceFields.Should().BeEmpty();
    }

    [Fact]
    public void AnalyzeFinding_empty_trace_has_ratio_zero()
    {
        Finding finding = new()
        {
            FindingId = "b",
            EngineType = "empty-engine",
            Trace = new ExplainabilityTrace(),
        };

        TraceCompletenessScore score = ExplainabilityTraceCompletenessAnalyzer.AnalyzeFinding(finding);

        score.PopulatedFieldCount.Should().Be(0);
        score.CompletenessRatio.Should().Be(0.0);
    }

    [Fact]
    public void AnalyzeFinding_mixed_trace_three_of_six()
    {
        Finding finding = new()
        {
            FindingId = "c",
            EngineType = "mixed",
            Trace = new ExplainabilityTrace
            {
                GraphNodeIdsExamined = ["x"],
                RulesApplied = ["rule"],
                DecisionsTaken = ["decided"],
            },
        };

        TraceCompletenessScore score = ExplainabilityTraceCompletenessAnalyzer.AnalyzeFinding(finding);

        score.PopulatedFieldCount.Should().Be(3);
        score.CompletenessRatio.Should().BeApproximately(3.0 / 7.0, 0.0001);
        score.MissingTraceFields.Should().BeEquivalentTo(
            ["Alternative paths considered", "Notes", "Citations", "Reasoning trace"],
            opts => opts.WithoutStrictOrdering());
    }

    [Fact]
    public void AnalyzeFinding_null_trace_treated_as_empty()
    {
        Finding finding = new()
        {
            FindingId = "d",
            EngineType = "null-trace",
            Trace = null!,
        };

        TraceCompletenessScore score = ExplainabilityTraceCompletenessAnalyzer.AnalyzeFinding(finding);

        score.PopulatedFieldCount.Should().Be(0);
        score.CompletenessRatio.Should().Be(0.0);
        score.MissingTraceFields.Should().HaveCount(7);
    }

    [Fact]
    public void AnalyzeFinding_whitespace_only_lists_do_not_count()
    {
        Finding finding = new()
        {
            FindingId = "e",
            EngineType = "ws",
            Trace = new ExplainabilityTrace
            {
                GraphNodeIdsExamined = ["  ", ""],
                RulesApplied = ["real"],
            },
        };

        TraceCompletenessScore score = ExplainabilityTraceCompletenessAnalyzer.AnalyzeFinding(finding);

        score.HasGraphNodeIds.Should().BeFalse();
        score.HasRulesApplied.Should().BeTrue();
        score.PopulatedFieldCount.Should().Be(1);
        score.MissingTraceFields.Should().Contain("Graph nodes examined");
    }

    [Fact]
    public void AnalyzeSnapshot_aggregates_by_engine_type()
    {
        FindingsSnapshot snapshot = new()
        {
            Findings =
            [
                new Finding
                {
                    FindingId = "1",
                    EngineType = "alpha",
                    Trace = new ExplainabilityTrace { DecisionsTaken = ["a"] },
                },
                new Finding
                {
                    FindingId = "2",
                    EngineType = "alpha",
                    Trace = new ExplainabilityTrace
                    {
                        GraphNodeIdsExamined = ["n"],
                        RulesApplied = ["r"],
                        DecisionsTaken = ["d"],
                        AlternativePathsConsidered = ["x"],
                        Notes = ["y"],
                    },
                },
                new Finding
                {
                    FindingId = "3",
                    EngineType = "beta",
                    Trace = new ExplainabilityTrace { Notes = ["only-notes"] },
                },
            ],
        };

        TraceCompletenessSummary summary = ExplainabilityTraceCompletenessAnalyzer.AnalyzeSnapshot(snapshot);

        summary.TotalFindings.Should().Be(3);
        summary.ByEngine.Should().HaveCount(2);
        summary.ByEngine[0].EngineType.Should().Be("alpha");
        summary.ByEngine[0].FindingCount.Should().Be(2);
        summary.ByEngine[0].DecisionsTakenPopulatedCount.Should().Be(2);
        summary.ByEngine[1].EngineType.Should().Be("beta");
        summary.ByEngine[1].FindingCount.Should().Be(1);
        summary.ByEngine[1].NotesPopulatedCount.Should().Be(1);
        summary.OverallCompletenessRatio.Should().BeGreaterThan(0);
    }

    [Fact]
    public void AnalyzeSnapshot_combines_case_variants_of_the_same_engine()
    {
        FindingsSnapshot snapshot = new()
        {
            Findings =
            [
                new Finding { FindingId = "f-1", EngineType = "capacity", Trace = new ExplainabilityTrace { Notes = ["Observed demand."] } },
                new Finding { FindingId = "f-2", EngineType = "CAPACITY", Trace = new ExplainabilityTrace() },
            ],
        };

        TraceCompletenessSummary summary = ExplainabilityTraceCompletenessAnalyzer.AnalyzeSnapshot(snapshot);

        EngineTraceCompleteness engine = summary.ByEngine.Should().ContainSingle().Subject;
        engine.FindingCount.Should().Be(2);
        engine.NotesPopulatedCount.Should().Be(1);
        engine.CompletenessRatio.Should().BeApproximately(1.0 / 14.0, 0.0001);
        summary.OverallCompletenessRatio.Should().BeApproximately(1.0 / 14.0, 0.0001);
    }

    [Fact]
    public void AnalyzeFinding_sentinel_alternative_path_does_not_count_as_populated()
    {
        Finding finding = new()
        {
            FindingId = "sentinel",
            EngineType = "rule",
            Trace = new ExplainabilityTrace
            {
                AlternativePathsConsidered = [ExplainabilityTraceMarkers.RuleBasedDeterministicSinglePathNote],
            },
        };

        TraceCompletenessScore score = ExplainabilityTraceCompletenessAnalyzer.AnalyzeFinding(finding);

        score.HasAlternativePaths.Should().BeFalse();
        score.PopulatedFieldCount.Should().Be(0);
        score.CompletenessRatio.Should().Be(0.0);
    }

    [Fact]
    public void IsMissingOrEmpty_true_for_null_empty_and_sentinel_only_traces()
    {
        ExplainabilityTraceCompletenessAnalyzer.IsMissingOrEmpty(null).Should().BeTrue();
        ExplainabilityTraceCompletenessAnalyzer.IsMissingOrEmpty(new ExplainabilityTrace()).Should().BeTrue();
        ExplainabilityTraceCompletenessAnalyzer.IsMissingOrEmpty(new ExplainabilityTrace
        {
            AlternativePathsConsidered = [ExplainabilityTraceMarkers.RuleBasedDeterministicSinglePathNote],
        }).Should().BeTrue();
    }

    [Fact]
    public void IsMissingOrEmpty_false_when_any_meaningful_field_is_populated()
    {
        ExplainabilityTraceCompletenessAnalyzer.IsMissingOrEmpty(new ExplainabilityTrace
        {
            Notes = ["evidence:doc:1"],
        }).Should().BeFalse();
    }

    [Fact]
    public void AnalyzeSnapshot_zero_findings_returns_empty_by_engine()
    {
        FindingsSnapshot snapshot = new()
        {
            Findings = []
        };

        TraceCompletenessSummary summary = ExplainabilityTraceCompletenessAnalyzer.AnalyzeSnapshot(snapshot);

        summary.TotalFindings.Should().Be(0);
        summary.OverallCompletenessRatio.Should().Be(0.0);
        summary.ByEngine.Should().BeEmpty();
    }
}
