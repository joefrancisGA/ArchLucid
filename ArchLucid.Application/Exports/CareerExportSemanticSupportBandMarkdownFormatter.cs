using System.Text;

using ArchLucid.Application.Findings;
using ArchLucid.Application.Pilots;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Exports;

/// <summary>
///     AS-071: semantic support band stamp for career markdown exports (mirrors
///     <c>finding-semantic-support-band-export.ts</c>).
/// </summary>
public static class CareerExportSemanticSupportBandMarkdownFormatter
{
    public const string UncheckedWarnLine =
        "Remaining Unchecked decision-grade rows still warn after Record finalize. The judge may have reduced the count; remaining Unchecked is not hidden.";

    internal const string TemporalHoldNotice =
        "Decision-grade findings with insufficient timing evidence were omitted from semantic-support totals.";

    public static string FormatMarkdown(IReadOnlyList<Finding>? findings)
    {
        if (findings is not { Count: > 0 })
        {
            return string.Empty;
        }

        bool held = findings.Any(f => DecisionGradeFindingExportFilter.IsDecisionGradeForExport(f) &&
            FindingTemporalConclusionHold.Read(f) is not null);
        var eligible = held ? findings.Where(f => FindingTemporalConclusionHold.Read(f) is null).ToArray() : findings;
        FirstValueReportSemanticSupportBandSummary.SemanticSupportBandStampCounts counts =
            CountDecisionGradeSemanticSupportBands(eligible);
        string? stampLine = FirstValueReportSemanticSupportBandSummary.FormatStampSemanticSupportBandLine(counts);

        if (stampLine is null)
        {
            return held ? $"## Semantic support\n\n{TemporalHoldNotice}\n\n" : string.Empty;
        }

        StringBuilder sb = new();
        sb.AppendLine("## Semantic support");
        sb.AppendLine();
        sb.AppendLine(
            $"Scorer version: `{CareerExportSemanticSupportBandScorerVersionResolver.ResolveStampVersion(eligible)}`.");
        sb.AppendLine(stampLine);
        sb.AppendLine();

        if (held)
        {
            sb.AppendLine(TemporalHoldNotice);
            sb.AppendLine();
        }

        if (counts.Unchecked > 0)
        {
            sb.AppendLine(UncheckedWarnLine);
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static FirstValueReportSemanticSupportBandSummary.SemanticSupportBandStampCounts
        CountDecisionGradeSemanticSupportBands(IReadOnlyList<Finding> findings)
    {
        int supported = 0;
        int uncheckedCount = 0;
        int unsupported = 0;
        int notScored = 0;
        int decisionGradeTotal = 0;

        foreach (Finding finding in findings)
        {
            if (!DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding))
            {
                continue;
            }

            decisionGradeTotal++;
            FindingSemanticSupportBand band =
                FirstValueReportSemanticSupportBandSummary.ResolveDecisionGradeSemanticSupportBand(
                    finding.SemanticSupportBand);

            switch (band)
            {
                case FindingSemanticSupportBand.Supported:
                    supported++;
                    break;
                case FindingSemanticSupportBand.Unchecked:
                    uncheckedCount++;
                    break;
                case FindingSemanticSupportBand.Unsupported:
                    unsupported++;
                    break;
                default:
                    notScored++;
                    break;
            }
        }

        return new FirstValueReportSemanticSupportBandSummary.SemanticSupportBandStampCounts(
            supported,
            uncheckedCount,
            unsupported,
            notScored,
            decisionGradeTotal);
    }
}
