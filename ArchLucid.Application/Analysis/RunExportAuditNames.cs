namespace ArchLucid.Application.Analysis;

/// <summary>
///     Stable taxonomic strings for <see cref="IRunExportAuditService.RecordAsync" /> exportType /
///     format / resolutionReason values (DOCX sync + async paths).
/// </summary>
public static class RunExportAuditNames
{
    public const string FormatDocx = "docx";

    public const string ArchitecturePackageDocx = "architecture-package-docx";

    public const string AnalysisReportDocxAsync = "analysis-report-docx-async";

    public const string AnalysisReportConsultingDocx = "analysis-report-consulting-docx";

    public const string AnalysisReportConsultingDocxAsync = "analysis-report-consulting-docx-async";

    public const string ResolutionArchitecturePackageSync = "architecture-package-sync";

    public const string ResolutionAsyncBackgroundJob = "async-background-job";
}