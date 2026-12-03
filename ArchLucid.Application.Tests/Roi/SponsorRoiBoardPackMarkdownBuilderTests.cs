using ArchLucid.Application.Exports;
using ArchLucid.Application.Roi;
using ArchLucid.Contracts.Roi;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Roi;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SponsorRoiBoardPackMarkdownBuilderTests
{
    [Fact]
    public void Build_includes_hero_savings_top_issues_and_system_table()
    {
        SponsorRoiSummaryResponse summary = new()
        {
            TotalEstimatedUsdSavings = 12500m,
            SystemCount = 1,
            LatestRunCount = 1,
            TopSystemicIssues =
            [
                new SystemicIssueSummary { Category = "Security", Severity = "Critical", Count = 3 }
            ],
            EaDiscountMultiplier = 0.85m,
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.EaAdjusted,
            Systems =
            [
                new SystemLatestRunRoi
                {
                    SystemName = "Payments",
                    RunId = "11111111-1111-1111-1111-111111111111",
                    CommittedUtc = new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc),
                    EstimatedUsdSavings = 12500m
                }
            ]
        };

        string markdown = SponsorRoiBoardPackMarkdownBuilder.Build(
            "Acme Corp",
            new DateTime(2026, 5, 24, 10, 0, 0, DateTimeKind.Utc),
            summary,
            "00-abc-trace");

        markdown.Should().Contain("Acme Corp");
        markdown.Should().Contain("$12,500");
        markdown.Should().Contain("EA-adjusted");
        markdown.Should().Contain("0.85");
        markdown.Should().Contain("Security");
        markdown.Should().Contain("Payments");
        markdown.Should().Contain("00-abc-trace");
        markdown.Should().Contain(SendableExportCoverComposer.SponsorRoiNonSummingHeadlineLine);
        markdown.Should().Contain(SendableExportCoverComposer.PolicyPackInfluenceHonestyLine);
    }

    [Fact]
    public void Build_labels_missing_system_savings_and_commit_time_as_not_stored()
    {
        SponsorRoiSummaryResponse summary = new()
        {
            Systems =
            [
                new SystemLatestRunRoi
                {
                    SystemName = "Payments",
                    RunId = "run-1",
                    CommittedUtc = null,
                    EstimatedUsdSavings = null,
                }
            ]
        };

        string markdown = SponsorRoiBoardPackMarkdownBuilder.Build(
            "Acme Corp",
            DateTime.UtcNow,
            summary,
            null);

        markdown.Should().Contain("Committed time was not stored.");
        markdown.Should().Contain("Estimated savings was not stored.");
    }

    [Fact]
    public void Build_keeps_multiline_labels_and_pipe_text_in_their_original_rows()
    {
        SponsorRoiSummaryResponse summary = new()
        {
            TopSystemicIssues =
            [
                new SystemicIssueSummary { Category = "Network\rPaths", Severity = "High\r\nRisk", Count = 2 }
            ],
            Systems =
            [
                new SystemLatestRunRoi { SystemName = "Payments|Gateway\rEast", RunId = "run-1" }
            ]
        };

        string markdown = SponsorRoiBoardPackMarkdownBuilder.Build(
            "Acme Corp", new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), summary, null);

        markdown.Should().Contain("| Network Paths | High Risk | 2 |");
        markdown.Should().Contain(
            "| Payments/Gateway East | `run-1` | Committed time was not stored. | Estimated savings was not stored. |");
    }
    [Fact]
    public void Build_distinguishes_empty_systems_and_trace_ids()
    {
        SponsorRoiSummaryResponse summary = new();

        string markdown = SponsorRoiBoardPackMarkdownBuilder.Build("Acme Corp", DateTime.UtcNow, summary, string.Empty);

        markdown.Should().Contain("Systems were stored empty.");
        markdown.Should().Contain("Support trace ID was stored empty.");
    }

}
