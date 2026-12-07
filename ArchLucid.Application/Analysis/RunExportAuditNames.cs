namespace ArchLucid.Application.Analysis;

/// <summary>
///     Stable taxonomic strings for <see cref="IRunExportAuditService.RecordAsync" /> exportType /
///     format / resolutionReason values (DOCX sync + async paths).
/// </summary>
public static class RunExportAuditNames
{
    public static readonly string FormatDocx = "docx";

    public static readonly string ArchitecturePackageDocx = "architecture-package-docx";

    public static readonly string AnalysisReportDocxAsync = "analysis-report-docx-async";

    public static readonly string AnalysisReportConsultingDocxAsync = "analysis-report-consulting-docx-async";

    public static readonly string ResolutionArchitecturePackageSync = "architecture-package-sync";

    public static readonly string ResolutionAsyncBackgroundJob = "async-background-job";
}