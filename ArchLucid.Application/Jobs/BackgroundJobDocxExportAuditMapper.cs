using ArchLucid.Application.Analysis;

namespace ArchLucid.Application.Jobs;

/// <summary>
///     Maps async DOCX job payloads into <see cref="PersistedAnalysisExportRequest" /> for
///     <see cref="IRunExportAuditService.RecordAsync" /> (TB-956 / INV-003 metadata + Required audit).
/// </summary>
internal static class BackgroundJobDocxExportAuditMapper
{
    public static PersistedAnalysisExportRequest FromAnalysisPayload(AnalysisReportDocxJobPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return new PersistedAnalysisExportRequest
        {
            IncludeEvidence = payload.IncludeEvidence,
            IncludeExecutionTraces = payload.IncludeExecutionTraces,
            IncludeManifest = payload.IncludeManifest,
            IncludeDiagram = payload.IncludeDiagram,
            IncludeSummary = payload.IncludeSummary,
            IncludeDeterminismCheck = payload.IncludeDeterminismCheck,
            DeterminismIterations = payload.DeterminismIterations,
            IncludeManifestCompare = payload.IncludeManifestCompare,
            CompareManifestVersion = payload.CompareManifestVersion,
            IncludeAgentResultCompare = payload.IncludeAgentResultCompare,
            CompareRunId = payload.CompareRunId,
        };
    }

    public static PersistedAnalysisExportRequest FromConsultingPayload(ConsultingDocxJobPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return new PersistedAnalysisExportRequest
        {
            TemplateProfile = payload.TemplateProfile,
            Audience = payload.Audience,
            ExternalDelivery = payload.ExternalDelivery,
            ExecutiveFriendly = payload.ExecutiveFriendly,
            RegulatedEnvironment = payload.RegulatedEnvironment,
            NeedDetailedEvidence = payload.NeedDetailedEvidence,
            NeedExecutionTraces = payload.NeedExecutionTraces,
            NeedDeterminismOrCompareAppendices = payload.NeedDeterminismOrCompareAppendices,
            IncludeEvidence = payload.IncludeEvidence,
            IncludeExecutionTraces = payload.IncludeExecutionTraces,
            IncludeManifest = payload.IncludeManifest,
            IncludeDiagram = payload.IncludeDiagram,
            IncludeSummary = payload.IncludeSummary,
            IncludeDeterminismCheck = payload.IncludeDeterminismCheck,
            DeterminismIterations = payload.DeterminismIterations,
            IncludeManifestCompare = payload.IncludeManifestCompare,
            CompareManifestVersion = payload.CompareManifestVersion,
            IncludeAgentResultCompare = payload.IncludeAgentResultCompare,
            CompareRunId = payload.CompareRunId,
            ReviewBoardWhitelabelFirmDisplayName = payload.ReviewBoardWhitelabelFirmDisplayName,
            ReviewBoardWhitelabelClientEngagementTitle = payload.ReviewBoardWhitelabelClientEngagementTitle,
            ReviewBoardWhitelabelLogoBlobReference = string.IsNullOrWhiteSpace(payload.ReviewBoardWhitelabelLogoBase64)
                ? null
                : "inline-logo-supplied",
        };
    }
}
