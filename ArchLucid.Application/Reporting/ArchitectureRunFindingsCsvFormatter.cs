using System.Globalization;
using System.Linq;
using System.Text;

using ArchLucid.Application.Agents;
using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Reporting;

/// <summary>
/// Flattens <see cref="ArchitectureRunDetail" /> findings across agent results into RFC 4180-style CSV (<c>\n</c> line endings).
/// </summary>
public static class ArchitectureRunFindingsCsvFormatter
{
    internal const string ConfidenceScoreNotStoredLabel = "Confidence score was not stored.";

    internal const string StoredConfidenceScoreExportPrefix = "Stored confidence score: ";

    internal const string EvaluationConfidenceScoreExportPrefix = "Evaluation confidence score: ";

    internal const string EstimatedUsdSavingsExportPrefix = "Estimated USD savings: ";

    internal const string EstimatedSavingsNotStoredLabel = "Estimated savings were not stored.";

    internal const string CategoryNotStoredLabel = "Category was not stored.";

    internal const string FindingMessageNotStoredLabel = "Finding message was not stored.";

    internal const string EvidenceRefsOnRowEmptyLabel = "No evidence references were on this finding row.";

    internal const string EvidenceRefsNotStoredLabel = "Evidence refs were not stored.";

    internal const string EvidenceRefsStoredEmptyLabel = "Evidence refs were stored empty.";

    internal const string TrustLabelNotStoredLabel = "Trust label was not stored.";

    internal const string TrustLabelStoredEmptyLabel = "Trust label was stored empty.";

    internal const string TrustLabelReasonNotStoredLabel = "Trust label reason was not stored.";

    internal const string TrustLabelReasonStoredEmptyLabel = "Trust label reason was stored empty.";

    internal const string FindingsNotStoredReviewerLine = "Findings were not stored.";

    internal const string NoDecisionGradeFindingsReviewerLine = "No decision-grade findings were stored.";

    internal const string AgentResultFindingsListNotStoredReviewerLinePrefix =
        "Findings list was not stored on";

    internal static string FormatAgentResultFindingsListNotStoredReviewerLine(int nullFindingsListCount) =>
        nullFindingsListCount switch
        {
            <= 0 => "Findings list was not stored on one or more agent results.",
            1 => $"{AgentResultFindingsListNotStoredReviewerLinePrefix} 1 agent result.",
            _ => $"{AgentResultFindingsListNotStoredReviewerLinePrefix} {nullFindingsListCount} agent results.",
        };

    internal const string AgentResultFindingsListNotStoredReviewerLine =
        "Findings list was not stored on one or more agent results.";

    internal const string FindingNotMutedStatusLabel = "Finding is not muted.";

    internal const string ChecklistCoverageRowsOmittedLinePrefix = "Checklist coverage rows omitted from this file:";

    internal const string NoChecklistCoverageRowsOmittedLine = "No checklist coverage rows were omitted.";

    internal const string UnclassifiedClassificationRowsOmittedLinePrefix =
        "Unclassified classification rows omitted from this file:";

    internal const string NoUnclassifiedClassificationRowsOmittedLine =
        "No unclassified classification rows were omitted.";

    internal const string FindingClassificationDecisionGradeExportLabel = "Decision-grade finding";

    internal const string HumanReviewStatusNotStoredLabel = "Human review status was not stored.";

    internal const string DispositionNotStoredLabel = "Disposition was not stored.";

    internal const string DispositionNotStoredOnTrackingRowLabel =
        "Disposition was not stored on the ITSM tracking row.";

    internal const string RevisitTimeNotStoredLabel = "Revisit time was not stored.";

    internal const string RevisitTimeNotStoredOnTrackingRowLabel =
        "Revisit time was not stored on the ITSM tracking row.";

    internal const string FindingIdNotStoredLabel = "Finding id was not stored.";

    internal const string FindingIdStoredEmptyLabel = "Finding id was stored empty.";

    internal const string ResultIdNotStoredLabel = "Result id was not stored.";

    internal const string ResultIdStoredEmptyLabel = "Result id was stored empty.";

    internal const string TaskIdNotStoredLabel = "Task id was not stored.";

    internal const string TaskIdStoredEmptyLabel = "Task id was stored empty.";

    internal const string CategoryStoredEmptyLabel = "Category was stored empty.";

    internal const string FindingMessageStoredEmptyLabel = "Finding message was stored empty.";

    internal const string MuteReasonNotStoredLabel = "Mute reason was not stored.";

    internal const string MuteReasonStoredEmptyLabel = "Mute reason was stored empty.";

    internal const string ExternalProviderNotStoredLabel = "ITSM provider was not stored.";

    internal const string ExternalProviderStoredEmptyLabel = "ITSM provider was stored empty.";

    internal const string ExternalKeyNotStoredLabel = "ITSM external key was not stored.";

    internal const string ExternalKeyStoredEmptyLabel = "ITSM external key was stored empty.";

    internal const string ExternalUrlNotStoredLabel = "ITSM external URL was not stored.";

    internal const string ExternalUrlStoredEmptyLabel = "ITSM external URL was stored empty.";

    internal const string LinkedTicketsSummaryNotStoredLabel = "ITSM linked tickets summary was not stored.";

    internal const string LinkedTicketsSummaryStoredEmptyLabel = "ITSM linked tickets summary was stored empty.";

    internal const string NoItsmTrackingRowStoredLabel = "No ITSM tracking row was stored for this finding.";

    internal const string SourceAgentNotStoredLabel = "Source agent was not stored.";

    internal const string MuteReasonNotApplicableLabel =
        "Mute reason was not stored because the finding is not muted.";

    internal const string LegacyHeaderLine =
        "FindingId,ResultId,TaskId,SourceAgent,Severity,Category,PolicyRuleId,Message,EvidenceRefs,EstimatedUsdSavings,Status,MuteReason,ConfidenceScore";

    internal const string PolicyRuleIdNotStoredLabel = "Policy rule id was not stored.";

    internal const string PolicyRuleIdStoredEmptyLabel = "Policy rule id was stored empty.";

    internal const string TrustLabelHeaderSuffix = "TrustLabel,TrustLabelReason";

    internal const string ExternalTrackingHeaderSuffix =
        "Provider,ExternalKey,ExternalUrl,HumanReviewStatus,LatestDisposition,RevisitDueUtc,ItsmLinkedTicketsSummary";

    internal const string ClassificationHeaderSuffix = "Classification";

    internal const string HeaderLine =
        LegacyHeaderLine + "," + ClassificationHeaderSuffix + "," + TrustLabelHeaderSuffix + "," + ExternalTrackingHeaderSuffix;

    /// <returns>CSV text including header; empty findings yield header only.</returns>
    public static string BuildCsvContent(
        ArchitectureRunDetail detail,
        IReadOnlyDictionary<string, RunFindingExternalTrackingProjection>? trackingByFindingId = null,
        IReadOnlyList<Finding>? authorityFindings = null)
    {
        ArgumentNullException.ThrowIfNull(detail);
        authorityFindings ??= [];

        StringBuilder sb = new();

        if (detail.Results is null && authorityFindings.Count == 0)
        {
            sb.Append(FindingsNotStoredReviewerLine).Append('\n');
            sb.Append(HeaderLine).Append('\n');

            return sb.ToString();
        }

        int omittedChecklistCount = CountOmittedChecklistCoverageFindingsInDetail(detail);
        sb.Append(FormatChecklistCoverageOmissionReviewerLine(omittedChecklistCount)).Append('\n');
        int omittedUnclassifiedCount = CountOmittedUnclassifiedFindingsInDetail(detail);
        sb.Append(FormatUnclassifiedClassificationOmissionReviewerLine(omittedUnclassifiedCount)).Append('\n');
        sb.Append(HeaderLine).Append('\n');
        int lengthAfterHeader = sb.Length;

        foreach (AgentResult result in detail.Results ?? [])
        {
            AppendFindingsFromResult(sb, result, trackingByFindingId);
        }

        foreach (Finding finding in authorityFindings)
        {
            if (!DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding))
                continue;

            AppendFindingRow(sb, null, new ArchitectureFinding
            {
                FindingId = finding.FindingId,
                SourceAgentStored = false,
                Severity = finding.Severity,
                Category = finding.Category,
                PolicyRuleId = finding.PolicyRuleId,
                Message = finding.Title,
                EvidenceRefs = finding.EvidenceRefs,
                Classification = finding.Classification,
            }, trackingByFindingId);
        }

        if (sb.Length == lengthAfterHeader)
        {
            int nullFindingsListCount = detail.Results?.Count(result => result?.Findings is null) ?? 0;
            string emptyExportLine = nullFindingsListCount > 0
                ? FormatAgentResultFindingsListNotStoredReviewerLine(nullFindingsListCount)
                : NoDecisionGradeFindingsReviewerLine;

            sb.Insert(0, $"{emptyExportLine}\n");
        }

        return sb.ToString();
    }

    /// <summary>Distinct logical finding ids across agent results (null-safe).</summary>
    public static IReadOnlyList<string> CollectFindingIds(ArchitectureRunDetail detail)
    {
        ArgumentNullException.ThrowIfNull(detail);

        if (detail.Results is null || detail.Results.Count == 0)
            return [];

        HashSet<string> ids = new(StringComparer.Ordinal);

        foreach (AgentResult result in detail.Results)
        {
            if (result?.Findings is null || result.Findings.Count == 0)
                continue;

            foreach (ArchitectureFinding finding in result.Findings)
            {
                if (finding is null
                    || string.IsNullOrWhiteSpace(finding.FindingId)
                    || !DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding))
                    continue;

                ids.Add(finding.FindingId.Trim());
            }
        }

        return ids.ToArray();
    }

    internal static IReadOnlyList<Finding> SelectAdditionalAuthorityFindings(
        ArchitectureRunDetail detail, IReadOnlyList<Finding> snapshotFindings)
    {
        HashSet<string> seen = new(CollectFindingIds(detail), StringComparer.Ordinal);
        return snapshotFindings.Where(finding => DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding)
            && !string.IsNullOrWhiteSpace(finding.FindingId) && seen.Add(finding.FindingId.Trim())).ToArray();
    }

    /// <summary>Count of findings under <paramref name="detail" /> (<c>null</c>-safe).</summary>
    public static int CountFindingsInDetail(ArchitectureRunDetail detail)
    {
        ArgumentNullException.ThrowIfNull(detail);

        if (detail.Results is null || detail.Results.Count == 0)
            return 0;

        int n = 0;

        foreach (AgentResult result in detail.Results)
        {
            if (result?.Findings is null || result.Findings.Count == 0)
            {
                continue;
            }

            foreach (ArchitectureFinding finding in result.Findings)
            {
                if (finding is not null && DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding))
                    n++;
            }
        }

        return n;
    }

    internal static string FormatChecklistCoverageOmissionReviewerLine(int omittedChecklistCount) =>
        omittedChecklistCount > 0
            ? $"{ChecklistCoverageRowsOmittedLinePrefix} {omittedChecklistCount}"
            : NoChecklistCoverageRowsOmittedLine;

    internal static string FormatUnclassifiedClassificationOmissionReviewerLine(int omittedUnclassifiedCount) =>
        omittedUnclassifiedCount > 0
            ? $"{UnclassifiedClassificationRowsOmittedLinePrefix} {omittedUnclassifiedCount}"
            : NoUnclassifiedClassificationRowsOmittedLine;

    /// <summary>Count of checklist-coverage rows excluded from CSV export.</summary>
    public static int CountOmittedChecklistCoverageFindingsInDetail(ArchitectureRunDetail detail)
    {
        ArgumentNullException.ThrowIfNull(detail);

        if (detail.Results is null || detail.Results.Count == 0)
            return 0;

        int n = 0;

        foreach (AgentResult result in detail.Results)
        {
            if (result?.Findings is null || result.Findings.Count == 0)
            {
                continue;
            }

            foreach (ArchitectureFinding finding in result.Findings)
            {
                if (finding is not null
                    && DecisionGradeFindingExportFilter.IsChecklistCoverageForExport(finding.Classification))
                {
                    n++;
                }
            }
        }

        return n;
    }

    /// <summary>Count of findings with no stored classification excluded from CSV export.</summary>
    public static int CountOmittedUnclassifiedFindingsInDetail(ArchitectureRunDetail detail)
    {
        ArgumentNullException.ThrowIfNull(detail);

        if (detail.Results is null || detail.Results.Count == 0)
            return 0;

        int n = 0;

        foreach (AgentResult result in detail.Results)
        {
            if (result?.Findings is null || result.Findings.Count == 0)
            {
                continue;
            }

            foreach (ArchitectureFinding finding in result.Findings)
            {
                if (finding is not null
                    && DecisionGradeFindingExportFilter.IsUnclassifiedForExport(finding.Classification))
                {
                    n++;
                }
            }
        }

        return n;
    }

    public static string FormatFindingStatus(bool isMuted) => isMuted ? "muted" : FindingNotMutedStatusLabel;

    internal static string FormatSeverityForExport(ArchitectureFinding finding)
    {
        if (!finding.SeverityStored)
        {
            return "Severity was not stored.";
        }

        string stored = finding.Severity.ToString();
        string reviewerLabel = MapReviewerSeverityLabel(finding.Severity);

        return $"Stored severity: {stored}. Reviewer label: {reviewerLabel}.";
    }

    internal static string FormatSeverityForExport(FindingSeverity severity)
    {
        string stored = severity.ToString();
        string reviewerLabel = MapReviewerSeverityLabel(severity);

        return $"Stored severity: {stored}. Reviewer label: {reviewerLabel}.";
    }

    private static string MapReviewerSeverityLabel(FindingSeverity severity) =>
        severity switch
        {
            FindingSeverity.Critical => "Critical",
            FindingSeverity.Error => "Error",
            FindingSeverity.Warning => "Warning",
            FindingSeverity.Info => "Info",
            _ => "Reviewer label was not stored.",
        };

    private static void AppendFindingsFromResult(
        StringBuilder sb,
        AgentResult? result,
        IReadOnlyDictionary<string, RunFindingExternalTrackingProjection>? trackingByFindingId)
    {
        if (result is null || result.Findings is null || result.Findings.Count == 0)
            return;

        foreach (ArchitectureFinding finding in result.Findings)
        {
            if (finding is null || !DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding))
                continue;

            AppendFindingRow(sb, result, finding, trackingByFindingId);
        }
    }

    private static void AppendFindingRow(
        StringBuilder sb,
        AgentResult? result,
        ArchitectureFinding finding,
        IReadOnlyDictionary<string, RunFindingExternalTrackingProjection>? trackingByFindingId)
    {
        string confidence = FormatConfidenceScore(finding);

        RunFindingExternalTrackingProjection? tracking = null;

        bool trackingEnrichmentLoaded = trackingByFindingId is not null;

        if (trackingEnrichmentLoaded
            && !string.IsNullOrWhiteSpace(finding.FindingId)
            && trackingByFindingId!.TryGetValue(finding.FindingId.Trim(), out RunFindingExternalTrackingProjection? mapped))
        {
            tracking = mapped;
        }

        sb.AppendJoin(
                ',',
                ExportFormatterService.EscapeCsvField(FormatFindingId(finding.FindingId)),
                ExportFormatterService.EscapeCsvField(FormatResultId(result?.ResultId)),
                ExportFormatterService.EscapeCsvField(FormatTaskId(result?.TaskId)),
                ExportFormatterService.EscapeCsvField(result is null ? SourceAgentNotStoredLabel : FormatSourceAgent(result, finding)),
                ExportFormatterService.EscapeCsvField(FormatSeverityForExport(finding)),
                ExportFormatterService.EscapeCsvField(FormatCategory(finding.Category)),
                ExportFormatterService.EscapeCsvField(FormatPolicyRuleId(finding.PolicyRuleId)),
                ExportFormatterService.EscapeCsvField(FormatMessage(finding.Message)),
                ExportFormatterService.EscapeCsvField(FormatEvidenceRefs(finding.EvidenceRefs)),
                ExportFormatterService.EscapeCsvField(FormatEstimatedUsdSavings(finding)),
                ExportFormatterService.EscapeCsvField(FormatFindingStatus(finding.IsMuted)),
                ExportFormatterService.EscapeCsvField(FormatMuteReason(finding.IsMuted, finding.MuteReason)),
                ExportFormatterService.EscapeCsvField(confidence),
                ExportFormatterService.EscapeCsvField(FormatClassificationForExport(finding.Classification)),
                ExportFormatterService.EscapeCsvField(FormatTrustLabel(finding.TrustLabel)),
                ExportFormatterService.EscapeCsvField(FormatTrustLabelReason(finding.TrustLabelReason)),
                ExportFormatterService.EscapeCsvField(FormatTrackingProvider(tracking, trackingEnrichmentLoaded)),
                ExportFormatterService.EscapeCsvField(FormatTrackingExternalKey(tracking, trackingEnrichmentLoaded)),
                ExportFormatterService.EscapeCsvField(FormatTrackingExternalUrl(tracking, trackingEnrichmentLoaded)),
                ExportFormatterService.EscapeCsvField(FormatHumanReviewStatus(tracking)),
                ExportFormatterService.EscapeCsvField(FormatDisposition(tracking)),
                ExportFormatterService.EscapeCsvField(FormatRevisitDueUtc(tracking)),
                ExportFormatterService.EscapeCsvField(FormatLinkedTicketsSummary(tracking, trackingEnrichmentLoaded)))
            .Append('\n');
    }

    private static string FormatFindingId(string? findingId)
    {
        if (findingId is null)
        {
            return FindingIdNotStoredLabel;
        }

        if (findingId.Length == 0 || string.IsNullOrWhiteSpace(findingId))
        {
            return FindingIdStoredEmptyLabel;
        }

        return findingId.Trim();
    }

    private static string FormatResultId(string? resultId)
    {
        if (resultId is null)
        {
            return ResultIdNotStoredLabel;
        }

        if (resultId.Length == 0 || string.IsNullOrWhiteSpace(resultId))
        {
            return ResultIdStoredEmptyLabel;
        }

        return resultId.Trim();
    }

    private static string FormatTaskId(string? taskId)
    {
        if (taskId is null)
        {
            return TaskIdNotStoredLabel;
        }

        if (taskId.Length == 0 || string.IsNullOrWhiteSpace(taskId))
        {
            return TaskIdStoredEmptyLabel;
        }

        return taskId.Trim();
    }

    private static string FormatMuteReason(bool isMuted, string? muteReason)
    {
        if (!isMuted)
        {
            return MuteReasonNotApplicableLabel;
        }

        if (muteReason is null)
        {
            return MuteReasonNotStoredLabel;
        }

        if (muteReason.Length == 0 || string.IsNullOrWhiteSpace(muteReason))
        {
            return MuteReasonStoredEmptyLabel;
        }

        return muteReason.Trim();
    }

    private static string FormatSourceAgent(AgentResult result, ArchitectureFinding finding)
    {
        if (!finding.SourceAgentStored)
        {
            return SourceAgentNotStoredLabel;
        }

        if (finding.SourceAgent != default)
        {
            return finding.SourceAgent.ToString();
        }

        AgentType agentType = AgentResultEnvelopeAgentTypeResolver.ResolveAgentType(result);

        return agentType == default ? SourceAgentNotStoredLabel : agentType.ToString();
    }

    private static string FormatTrackingProvider(
        RunFindingExternalTrackingProjection? tracking,
        bool trackingEnrichmentLoaded)
    {
        if (tracking is null)
        {
            return trackingEnrichmentLoaded
                ? NoItsmTrackingRowStoredLabel
                : ExternalProviderNotStoredLabel;
        }

        return tracking.Provider is null
            ? ExternalProviderNotStoredLabel
            : string.IsNullOrWhiteSpace(tracking.Provider)
                ? ExternalProviderStoredEmptyLabel
                : tracking.Provider.Trim();
    }

    private static string FormatTrackingExternalKey(
        RunFindingExternalTrackingProjection? tracking,
        bool trackingEnrichmentLoaded)
    {
        if (tracking is null)
        {
            return trackingEnrichmentLoaded
                ? NoItsmTrackingRowStoredLabel
                : ExternalKeyNotStoredLabel;
        }

        return tracking.ExternalKey is null
            ? ExternalKeyNotStoredLabel
            : string.IsNullOrWhiteSpace(tracking.ExternalKey)
                ? ExternalKeyStoredEmptyLabel
                : tracking.ExternalKey.Trim();
    }

    private static string FormatTrackingExternalUrl(
        RunFindingExternalTrackingProjection? tracking,
        bool trackingEnrichmentLoaded)
    {
        if (tracking is null)
        {
            return trackingEnrichmentLoaded
                ? NoItsmTrackingRowStoredLabel
                : ExternalUrlNotStoredLabel;
        }

        return tracking.ExternalUrl is null
            ? ExternalUrlNotStoredLabel
            : string.IsNullOrWhiteSpace(tracking.ExternalUrl)
                ? ExternalUrlStoredEmptyLabel
                : tracking.ExternalUrl.Trim();
    }

    private static string FormatLinkedTicketsSummary(
        RunFindingExternalTrackingProjection? tracking,
        bool trackingEnrichmentLoaded)
    {
        if (tracking is null)
        {
            return trackingEnrichmentLoaded
                ? NoItsmTrackingRowStoredLabel
                : LinkedTicketsSummaryNotStoredLabel;
        }

        return tracking.ItsmLinkedTicketsSummary is null
            ? LinkedTicketsSummaryNotStoredLabel
            : string.IsNullOrWhiteSpace(tracking.ItsmLinkedTicketsSummary)
                ? LinkedTicketsSummaryStoredEmptyLabel
                : tracking.ItsmLinkedTicketsSummary.Trim();
    }

    private static string FormatEstimatedUsdSavings(ArchitectureFinding finding)
    {
        if (finding.EstimatedUsdSavings.HasValue)
        {
            return EstimatedUsdSavingsExportPrefix
                + finding.EstimatedUsdSavings.Value.ToString(CultureInfo.InvariantCulture);
        }

        return EstimatedSavingsNotStoredLabel;
    }

    private static string FormatConfidenceScore(ArchitectureFinding finding)
    {
        if (finding.ConfidenceScore.HasValue)
        {
            return StoredConfidenceScoreExportPrefix
                + finding.ConfidenceScore.Value.ToString(CultureInfo.InvariantCulture);
        }

        if (finding.EvaluationConfidenceScore.HasValue)
        {
            return EvaluationConfidenceScoreExportPrefix
                + finding.EvaluationConfidenceScore.Value.ToString(CultureInfo.InvariantCulture);
        }

        return ConfidenceScoreNotStoredLabel;
    }

    private static string FormatCategory(string? category)
    {
        if (category is null)
        {
            return CategoryNotStoredLabel;
        }

        return string.IsNullOrWhiteSpace(category) ? CategoryStoredEmptyLabel : category.Trim();
    }

    internal static string FormatPolicyRuleId(string? policyRuleId)
    {
        if (policyRuleId is null)
        {
            return PolicyRuleIdNotStoredLabel;
        }

        if (policyRuleId.Length == 0 || string.IsNullOrWhiteSpace(policyRuleId))
        {
            return PolicyRuleIdStoredEmptyLabel;
        }

        return policyRuleId.Trim();
    }

    internal static string FormatClassificationForExport(FindingClassification? classification)
    {
        if (classification == FindingClassification.DecisionGradeFinding)
        {
            return FindingClassificationDecisionGradeExportLabel;
        }

        if (classification == FindingClassification.ChecklistCoverage)
        {
            return FindingClassification.ChecklistCoverage.ToString();
        }

        return DecisionGradeFindingExportFilter.FindingClassificationNotStoredLabel;
    }

    private static string FormatEvidenceRefs(IReadOnlyList<string>? evidenceRefs)
    {
        if (evidenceRefs is null)
        {
            return EvidenceRefsNotStoredLabel;
        }

        if (evidenceRefs.Count == 0)
        {
            return EvidenceRefsStoredEmptyLabel;
        }

        List<string> trimmed = evidenceRefs
            .Select(static reference => reference.Trim())
            .Where(static reference => reference.Length > 0)
            .ToList();

        return trimmed.Count == 0 ? EvidenceRefsStoredEmptyLabel : string.Join("; ", trimmed);
    }

    private static string FormatMessage(string? message)
    {
        if (message is null)
        {
            return FindingMessageNotStoredLabel;
        }

        return string.IsNullOrWhiteSpace(message) ? FindingMessageStoredEmptyLabel : message.Trim();
    }

    private static string FormatTrustLabel(string? trustLabel)
    {
        if (trustLabel is null)
        {
            return TrustLabelNotStoredLabel;
        }

        return string.IsNullOrWhiteSpace(trustLabel) ? TrustLabelStoredEmptyLabel : trustLabel.Trim();
    }

    private static string FormatTrustLabelReason(string? trustLabelReason)
    {
        if (trustLabelReason is null)
        {
            return TrustLabelReasonNotStoredLabel;
        }

        return string.IsNullOrWhiteSpace(trustLabelReason)
            ? TrustLabelReasonStoredEmptyLabel
            : trustLabelReason.Trim();
    }

    private static string FormatHumanReviewStatus(RunFindingExternalTrackingProjection? tracking)
    {
        if (tracking is null)
            return HumanReviewStatusNotStoredLabel;

        return FindingHumanReviewDispositionDivergence.FormatHumanReviewStatusForExport(
            tracking.HumanReviewStatus,
            tracking.LatestDisposition);
    }

    private static string FormatDisposition(RunFindingExternalTrackingProjection? tracking)
    {
        if (tracking is null || tracking.LatestDisposition is null)
        {
            return tracking is null
                ? DispositionNotStoredLabel
                : DispositionNotStoredOnTrackingRowLabel;
        }

        return tracking.LatestDisposition.Value.ToString();
    }

    private static string FormatRevisitDueUtc(RunFindingExternalTrackingProjection? tracking)
    {
        if (tracking is null || tracking.RevisitDueUtc is null)
        {
            return tracking is null
                ? RevisitTimeNotStoredLabel
                : RevisitTimeNotStoredOnTrackingRowLabel;
        }

        return tracking.RevisitDueUtc.Value.ToString("O", CultureInfo.InvariantCulture);
    }
}
