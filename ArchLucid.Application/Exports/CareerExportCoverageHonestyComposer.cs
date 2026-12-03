using System.Text;

using ArchLucid.Application.Architecture;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Pilots;
using ArchLucid.Core.Analysis;
using ArchLucid.Decisioning.Findings;

namespace ArchLucid.Application.Exports;

/// <summary>
///     Shared honesty block for sponsor PDF, consulting DOCX, and sponsor packet exports — mirrors
///     <c>career-export-coverage-honesty.ts</c> (PC-01 / PC-13).
/// </summary>
public static class CareerExportCoverageHonestyComposer
{
    public static CareerExportCoverageHonesty Resolve(CareerExportCoverageHonestyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.CoverageContext);

        InsightDensityMeasurementFloorContext measurementFloorContext = BuildMeasurementFloorContext(input);
        InsightDensityMeasurementFloorPresentation measurementFloor =
            InsightDensityMeasurementFloorPresenter.Present(input.EnginesSucceeded, measurementFloorContext);
        string? measurementFloorBlockedReason =
            InsightDensityMeasurementFloorPresenter.FormatCareerExportBlockedReason(
                input.EnginesSucceeded,
                input.CatalogAdvisoryEngineFailureCount);
        string? workingCareerExportBlockedReason = ResolveWorkingCareerExportBlockedReason(
            input,
            measurementFloorBlockedReason);

        StringBuilder sponsorMarkdownBuilder = new();
        SponsorReviewCoverageHonestyMarkdownFormatter.AppendMarkdownSection(sponsorMarkdownBuilder, input.CoverageContext);
        string sponsorHonestyMarkdown = sponsorMarkdownBuilder.ToString().Trim();

        bool blockedForWorkingCareerExport = input.WorkingDesk && workingCareerExportBlockedReason is not null;

        return new CareerExportCoverageHonesty(
            measurementFloor,
            workingCareerExportBlockedReason ?? measurementFloorBlockedReason,
            sponsorHonestyMarkdown,
            blockedForWorkingCareerExport);
    }

    private static string? ResolveWorkingCareerExportBlockedReason(
        CareerExportCoverageHonestyInput input,
        string? measurementFloorBlockedReason)
    {
        if (!input.WorkingDesk)
        {
            return null;
        }

        string? gateBlockedReason =
            PreCommitGovernanceGateCareerHonestyPresenter.FormatCareerExportBlockedReason(input.PreCommitGateEnabled);

        if (gateBlockedReason is not null)
        {
            return gateBlockedReason;
        }

        string? qualityGateBlockedReason = AgentOutputQualityGateCareerHonestyPresenter.FormatCareerExportBlockedReason(
            input.StructuralExecutionMode,
            input.IsSampleRun,
            input.HostAgentExecutionMode,
            input.HostQualityGateMode,
            input.AggregateQualityGateOutcome);

        if (qualityGateBlockedReason is not null)
        {
            return qualityGateBlockedReason;
        }

        return measurementFloorBlockedReason;
    }

    public static string FormatMarkdown(CareerExportCoverageHonestyInput input, TimeProvider? timeProvider = null)
        => BuildMarkdown(input, timeProvider, includeSponsorHonesty: true);

    private static string BuildMarkdown(
        CareerExportCoverageHonestyInput input,
        TimeProvider? timeProvider,
        bool includeSponsorHonesty)
    {
        ArgumentNullException.ThrowIfNull(input);

        CareerExportCoverageHonesty honesty = Resolve(input);
        List<string> sections =
        [
            FormatMeasurementFloorMarkdown(input).Trim(),
            "## Analysis coverage\n\n" + AnalysisCoverageCopy.Explain(AuthorityAnalysisCoverage.Evaluate(input.FindingsSnapshot)),
        ];

        string? contradictionMarkdown = AzureStorageCaptureConflictNotes.FormatForExport(input.FindingsSnapshot);
        if (contradictionMarkdown is not null)
        {
            sections.Add(contradictionMarkdown);
        }

        string classificationMarkdown = FormatClassificationBandMarkdown(input.ClassificationCounts).Trim();

        if (classificationMarkdown.Length > 0)
        {
            sections.Add(classificationMarkdown);
        }

        string semanticSupportMarkdown = CareerExportSemanticSupportBandMarkdownFormatter
            .FormatMarkdown(input.FindingsSnapshot?.Findings)
            .Trim();

        if (semanticSupportMarkdown.Length > 0)
        {
            sections.Add(semanticSupportMarkdown);
        }

        string estateGapMarkdown = ArchitectureInventoryEstateGapCopy
            .FormatCareerExportMarkdown(input.ArchitectureInventoryBound)
            .Trim();

        if (estateGapMarkdown.Length > 0)
        {
            sections.Add(estateGapMarkdown);
        }

        // Production callers omit the clock; TimeProvider.System is the same pattern as other Application composers.
        TimeProvider clock = timeProvider ?? TimeProvider.System;
        string freshnessMarkdown = ArchitectureInventorySnapshotFreshnessCopy
            .FormatCareerExportMarkdown(
                input.ArchitectureInventorySnapshotCapturedUtc,
                clock.GetUtcNow().UtcDateTime)
            .Trim();

        if (freshnessMarkdown.Length > 0)
        {
            sections.Add(freshnessMarkdown);
        }

        if (includeSponsorHonesty && honesty.SponsorHonestyMarkdown.Length > 0)
        {
            sections.Add(honesty.SponsorHonestyMarkdown);
        }

        if (honesty.BlockedForWorkingCareerExport && honesty.MeasurementFloorBlockedReason is not null)
        {
            sections.Add($"> **Incomplete for career use:** {honesty.MeasurementFloorBlockedReason}");
        }

        return string.Join("\n\n", sections);
    }

    public static string FormatPlainText(CareerExportCoverageHonestyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        (string? corePlain, IReadOnlyList<string> sponsorLines) = BuildCareerExportPlainTextParts(input);

        List<string> sections = [];

        if (corePlain is not null)
        {
            sections.Add(corePlain);
        }

        if (sponsorLines.Count > 0)
        {
            sections.Add(string.Join('\n', sponsorLines));
        }

        return string.Join("\n\n", sections);
    }

    internal static string ConvertMarkdownToPlainText(string markdown)
    {
        return markdown
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n')
            .Select(static line =>
            {
                string trimmed = line.TrimStart();

                if (trimmed.StartsWith("## ", StringComparison.Ordinal))
                {
                    return trimmed[3..].Trim();
                }

                if (trimmed.StartsWith("> ", StringComparison.Ordinal))
                {
                    return trimmed[2..].Replace("**", string.Empty, StringComparison.Ordinal).Trim();
                }

                return line.Replace("**", string.Empty, StringComparison.Ordinal);
            })
            .Aggregate(
                new StringBuilder(),
                static (builder, line) =>
                {
                    if (builder.Length > 0)
                    {
                        builder.Append('\n');
                    }

                    builder.Append(line);

                    return builder;
                },
                static builder => builder.ToString().Trim());
    }

    public static string? ResolveBlockedReason(CareerExportCoverageHonestyInput input)
    {
        CareerExportCoverageHonesty honesty = Resolve(input);

        if (!honesty.BlockedForWorkingCareerExport)
        {
            return null;
        }

        return honesty.MeasurementFloorBlockedReason;
    }

    public static void AppendMarkdownSection(StringBuilder sb, CareerExportCoverageHonestyInput input)
    {
        ArgumentNullException.ThrowIfNull(sb);
        ArgumentNullException.ThrowIfNull(input);

        string markdown = FormatMarkdown(input).Trim();

        if (markdown.Length == 0)
        {
            return;
        }

        sb.AppendLine(markdown);
        sb.AppendLine();
    }

    public static IReadOnlyList<string> RenderPlainTextLines(CareerExportCoverageHonestyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        (string? corePlain, IReadOnlyList<string> sponsorLines) = BuildCareerExportPlainTextParts(input);

        List<string> lines = [];

        if (corePlain is not null)
        {
            lines.AddRange(
                corePlain
                    .Replace("\r\n", "\n", StringComparison.Ordinal)
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        lines.AddRange(sponsorLines);

        return lines;
    }

    private static (string? CorePlain, IReadOnlyList<string> SponsorLines) BuildCareerExportPlainTextParts(
        CareerExportCoverageHonestyInput input)
    {
        string? corePlain = null;
        string coreMarkdown = BuildMarkdown(input, timeProvider: null, includeSponsorHonesty: false).Trim();

        if (coreMarkdown.Length > 0)
        {
            string converted = ConvertMarkdownToPlainText(coreMarkdown).Trim();

            if (converted.Length > 0)
            {
                corePlain = converted;
            }
        }

        IReadOnlyList<string> sponsorLines =
            SponsorReviewCoverageHonestyMarkdownFormatter.RenderPlainTextLines(input.CoverageContext);

        return (corePlain, sponsorLines);
    }

    public static string FormatMeasurementFloorMarkdown(CareerExportCoverageHonestyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        InsightDensityMeasurementFloorPresentation presentation =
            InsightDensityMeasurementFloorPresenter.Present(
                input.EnginesSucceeded,
                BuildMeasurementFloorContext(input));

        return $"## Measurement floor\n\n{presentation.Sentence}\n";
    }

    private static InsightDensityMeasurementFloorContext BuildMeasurementFloorContext(
        CareerExportCoverageHonestyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.CoverageContext);

        return new InsightDensityMeasurementFloorContext
        {
            ActorNodeCount = input.CoverageContext.ActorNodeCount,
            AnalysisStagesComplete = input.CoverageContext.AnalysisStagesComplete,
            JudgeSkippedByCap = input.JudgeSkippedByCap,
            JudgeConfiguredCap = input.FindingsSnapshot?.InsightDensityCuration?.JudgeConfiguredCap,
            JudgeEffectiveCap = input.FindingsSnapshot?.InsightDensityCuration?.JudgeEffectiveCap,
            HeldCheckLedgerEntries = input.FindingsSnapshot?.InsightDensityCuration?.HeldCheckLedgerEntries ?? [],
            HeldCheckSecondPass = input.FindingsSnapshot?.InsightDensityCuration?.HeldCheckSecondPass,
        };
    }

    public static string FormatMeasurementFloorMarkdown(int? enginesSucceeded)
    {
        InsightDensityMeasurementFloorPresentation presentation =
            InsightDensityMeasurementFloorPresenter.Present(enginesSucceeded);

        return $"## Measurement floor\n\n{presentation.Sentence}\n";
    }

    public static string FormatClassificationBandMarkdown(CareerExportClassificationCounts? counts)
    {
        string? bandLine = FormatClassificationBandLine(counts);

        if (bandLine is null)
        {
            return string.Empty;
        }

        return $"## Finding bands\n\n{bandLine}\n";
    }

    public static string? FormatClassificationBandLine(CareerExportClassificationCounts? counts)
    {
        if (counts is null)
        {
            return null;
        }

        int decisionGrade = Math.Max(0, counts.DecisionGrade);
        int checklist = Math.Max(0, counts.Checklist);
        int total = decisionGrade + checklist;

        if (total == 0)
        {
            return null;
        }

        return
            $"Decision-grade: {decisionGrade} · Checklist: {checklist} (ADR 0070 gate classification on this package snapshot).";
    }
}
