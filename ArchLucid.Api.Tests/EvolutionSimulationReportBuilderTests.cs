using System.Text.Json;

using ArchLucid.Api.Models.Evolution;
using ArchLucid.Api.Services.Evolution;
using ArchLucid.Contracts.Evolution;

using FluentAssertions;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EvolutionSimulationReportBuilderTests
{
    [Fact]
    public void Build_invalid_linked_runs_preserves_raw_snapshot_and_uses_unparsed_fallback()
    {
        const string raw = """{"title":"Plan","summary":"Summary","status":"Open","linkedArchitectureRunIds":null}""";
        EvolutionSimulationReportDocument report = EvolutionSimulationReportBuilder.Build(
            new EvolutionCandidateChangeSetRecord { PlanSnapshotJson = raw }, [], DateTime.UnixEpoch);

        report.PlanSnapshot.Should().BeNull();
        report.PlanSnapshotJson.Should().Be(raw);
        string markdown = EvolutionSimulationReportMarkdownFormatter.Format(report);
        markdown.Should().Contain("could not be parsed as structured fields").And.Contain(raw);
    }

    [Theory]
    [InlineData("\r")]
    [InlineData("\r\n")]
    [InlineData("\n")]
    public void Format_keeps_inline_summary_on_one_line(string separator)
    {
        EvolutionSimulationReportDocument report = EvolutionSimulationReportBuilder.Build(
            new EvolutionCandidateChangeSetRecord { Summary = $"first{separator}second" }, [], DateTime.UnixEpoch);

        string markdown = EvolutionSimulationReportMarkdownFormatter.Format(report);

        markdown.Should().Contain("- **Summary:** first second" + Environment.NewLine);
    }

    [Theory]
    [InlineData("Track *east*", @"Track \*east\*")]
    [InlineData("Compare _primary_ and ~secondary~", @"Compare \_primary\_ and \~secondary\~")]
    [InlineData("Review [east](pilot) with `agent-v2`", @"Review \[east\](pilot) with \`agent-v2\`")]
    [InlineData(@"Keep C:\Reports", @"Keep C:\\Reports")]
    public void Format_renders_report_labels_as_literal_markdown_text(string label, string expected)
    {
        EvolutionSimulationReportDocument report = EvolutionSimulationReportBuilder.Build(
            new EvolutionCandidateChangeSetRecord
            {
                Title = label,
                Summary = label,
                PlanSnapshotJson = JsonSerializer.Serialize(new
                {
                    title = label,
                    summary = label,
                    status = "Open",
                    linkedArchitectureRunIds = new[] { "run-1" }
                }),
            },
            [new EvolutionSimulationRunRecord { BaselineArchitectureRunId = "run-1", OutcomeJson = "{}" }],
            DateTime.UnixEpoch);

        string markdown = EvolutionSimulationReportMarkdownFormatter.Format(report);

        Assert.Contains($"- **Title:** {expected}{Environment.NewLine}", markdown);
        Assert.Contains($"- **Summary:** {expected}{Environment.NewLine}", markdown);
        Assert.Contains($"- **Plan title:** {expected}{Environment.NewLine}", markdown);
        Assert.Contains("- Before: baseline run `run-1` appears on the plan snapshot", markdown);
    }

    [SkippableFact]
    public void Build_EmptyRuns_ProducesDocumentWithCandidateAndPlanAndDiffSectionReady()
    {
        string planJson = JsonSerializer.Serialize(
            new
            {
                planId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
                themeId = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"),
                title = "Plan T",
                summary = "Plan S",
                priorityScore = 3,
                priorityExplanation = "Because tests.",
                status = "Open",
                actionStepCount = 2,
                linkedArchitectureRunIds = new[] { "run-1" }
            });

        EvolutionCandidateChangeSetRecord candidate = new()
        {
            CandidateChangeSetId = Guid.Parse("cccccccc-dddd-eeee-ffff-000000000001"),
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            SourcePlanId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            Status = EvolutionCandidateChangeSetStatusValues.Draft,
            Title = "Candidate title",
            Summary = "Candidate summary body.",
            PlanSnapshotJson = planJson,
            DerivationRuleVersion = "60R-v1",
            CreatedUtc = TimeProvider.System.UtcNowDateTime()
        };

        EvolutionSimulationReportDocument document =
            EvolutionSimulationReportBuilder.Build(candidate, [], TimeProvider.System.UtcNowDateTime());

        document.SchemaVersion.Should().Be(EvolutionSimulationReportDocument.ExportSchemaVersion);
        document.Candidate.Title.Should().Be("Candidate title");
        document.PlanSnapshot.Should().NotBeNull();
        document.PlanSnapshot!.Title.Should().Be("Plan T");
        document.SimulationRuns.Should().BeEmpty();

        string markdown = EvolutionSimulationReportMarkdownFormatter.Format(document);
        markdown.Should().Contain("Candidate summary body.");
        markdown.Should().Contain("Because tests.");
        markdown.Should().Contain("No simulation rows persisted");
    }

    [SkippableFact]
    public void Build_WithEnvelopeOutcome_IncludesDiffSummaryAndEvaluationSectionInMarkdown()
    {
        string planJson = JsonSerializer.Serialize(
            new
            {
                planId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
                themeId = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"),
                title = "Plan T",
                summary = "Plan S",
                priorityScore = 1,
                priorityExplanation = (string?)null,
                status = "Open",
                actionStepCount = 1,
                linkedArchitectureRunIds = new[] { "run-x" }
            });

        EvolutionCandidateChangeSetRecord candidate = new()
        {
            CandidateChangeSetId = Guid.Parse("cccccccc-dddd-eeee-ffff-000000000002"),
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            SourcePlanId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            Status = EvolutionCandidateChangeSetStatusValues.Simulated,
            Title = "Cand",
            Summary = "Cand sum",
            PlanSnapshotJson = planJson,
            DerivationRuleVersion = "60R-v1",
            CreatedUtc = TimeProvider.System.UtcNowDateTime()
        };

        const string outcomeJson =
            """
            {"schemaVersion":"60R-v2","shadow":{"error":null,"architectureRunId":"run-x","evaluationMode":"ReadOnlyArchitectureAnalysis","runStatus":"Succeeded","manifestVersion":"1.0","hasManifest":true,"summaryLength":10,"warningCount":1},"evaluation":{"simulationScore":0.5,"determinismScore":null,"regressionRiskScore":null,"improvementDelta":0.1,"regressionSignals":["sig-a"],"confidenceScore":0.9},"explanationSummary":"All good."}
            """;

        EvolutionSimulationRunRecord run = new()
        {
            SimulationRunId = Guid.Parse("dddddddd-eeee-ffff-0000-111111111111"),
            CandidateChangeSetId = candidate.CandidateChangeSetId,
            BaselineArchitectureRunId = "run-x",
            EvaluationMode = EvolutionEvaluationModeValues.ReadOnlyArchitectureAnalysis,
            OutcomeJson = outcomeJson,
            WarningsJson = null,
            CompletedUtc = TimeProvider.System.UtcNowDateTime(),
            IsShadowOnly = true
        };

        EvolutionSimulationReportDocument document =
            EvolutionSimulationReportBuilder.Build(candidate, [run], TimeProvider.System.UtcNowDateTime());

        document.SimulationRuns.Should().ContainSingle();
        document.SimulationRuns[0].DiffSummaryLines.Should().NotBeEmpty();
        document.SimulationRuns[0].DiffSummaryLines.Should().Contain(line =>
            line.Contains("appears on the plan snapshot", StringComparison.Ordinal));
        document.SimulationRuns[0].DiffSummaryLines.Should()
            .Contain(line => line.Contains("run status", StringComparison.OrdinalIgnoreCase));

        string markdown = EvolutionSimulationReportMarkdownFormatter.Format(document);
        markdown.Should().Contain("Diff summary");
        markdown.Should().Contain("Evaluation scores");
        markdown.Should().Contain("All good.");
    }

    [SkippableFact]
    public void Build_UnreadableStoredOutcome_RetainsThatRowAndParsesOtherRows()
    {
        DateTime firstCompleted = new(2026, 7, 3, 10, 0, 0, DateTimeKind.Utc);
        EvolutionSimulationRunRecord unreadable = new()
        {
            BaselineArchitectureRunId = "first",
            CompletedUtc = firstCompleted,
            OutcomeJson = "null"
        };
        EvolutionSimulationRunRecord valid = new()
        {
            BaselineArchitectureRunId = "second",
            CompletedUtc = firstCompleted.AddMinutes(1),
            OutcomeJson = """{"schemaVersion":"60R-v2","shadow":{"architectureRunId":"second"},"evaluation":{"simulationScore":0.5}}"""
        };

        EvolutionSimulationReportDocument report = EvolutionSimulationReportBuilder.Build(
            new EvolutionCandidateChangeSetRecord(), [valid, unreadable], firstCompleted.AddMinutes(2));

        report.SimulationRuns.Should().HaveCount(2);
        report.SimulationRuns[0].OutcomeJson.Should().Be(unreadable.OutcomeJson);
        report.SimulationRuns[0].OutcomeShadowKind.Should().Be("invalid");
        report.SimulationRuns[0].EvaluationScore.Should().BeNull();
        report.SimulationRuns[1].ShadowOutcome!.ArchitectureRunId.Should().Be("second");
        report.SimulationRuns[1].EvaluationScore!.SimulationScore.Should().Be(0.5);
        EvolutionSimulationReportMarkdownFormatter.Format(report).Should().Contain("parse kind: invalid");
    }
}
