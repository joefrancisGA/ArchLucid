using ArchLucid.Application.Findings.DecisionGradeVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Findings.FindingVerification;

public sealed class FindingVerificationReportExportApplicationService(
    IAppendOnlyFindingVerificationReportRepository verificationReportRepository,
    IAuthorityQueryService authorityQueryService,
    IFindingVerificationReportExportService exportService) : IFindingVerificationReportExportApplicationService
{
    private readonly IAppendOnlyFindingVerificationReportRepository _verificationReportRepository =
        verificationReportRepository ?? throw new ArgumentNullException(nameof(verificationReportRepository));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IFindingVerificationReportExportService _exportService =
        exportService ?? throw new ArgumentNullException(nameof(exportService));

    public Task<byte[]> ExportMarkdownAsync(
        ScopeContext scope,
        Guid runId,
        Guid reportId,
        CancellationToken cancellationToken = default) =>
        ExportAsync(scope, runId, reportId, _exportService.RenderMarkdown, cancellationToken);

    public Task<byte[]> ExportDocxAsync(
        ScopeContext scope,
        Guid runId,
        Guid reportId,
        CancellationToken cancellationToken = default) =>
        ExportAsync(scope, runId, reportId, _exportService.RenderDocx, cancellationToken);

    // In-process path for a trusted producer. The public download route does not
    // accept caller-supplied receipts, and does not use this overload.
    internal Task<byte[]> ExportMarkdownWithIndependentAssessmentAsync(
        ScopeContext scope,
        Guid runId,
        Guid reportId,
        IndependentFindingVerificationReceipt receipt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        return ExportAsync(scope, runId, reportId, _exportService.RenderMarkdown, cancellationToken, receipt);
    }

    // Same trusted in-process source join as Markdown; no public route accepts a receipt.
    internal Task<byte[]> ExportDocxWithIndependentAssessmentAsync(
        ScopeContext scope,
        Guid runId,
        Guid reportId,
        IndependentFindingVerificationReceipt receipt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        return ExportAsync(scope, runId, reportId, _exportService.RenderDocx, cancellationToken, receipt);
    }

    private async Task<byte[]> ExportAsync(
        ScopeContext scope,
        Guid runId,
        Guid reportId,
        Func<FindingVerificationReportDocumentModel, byte[]> render,
        CancellationToken cancellationToken,
        IndependentFindingVerificationReceipt? receipt = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(render);

        FindingVerificationReportDocumentModel model =
            await BuildDocumentModelAsync(scope, runId, reportId, cancellationToken, receipt);

        return render(model);
    }

    private async Task<FindingVerificationReportDocumentModel> BuildDocumentModelAsync(
        ScopeContext scope,
        Guid runId,
        Guid reportId,
        CancellationToken cancellationToken,
        IndependentFindingVerificationReceipt? receipt)
    {
        FindingVerificationReportRecord? record =
            await _verificationReportRepository.GetByIdAsync(scope, reportId, cancellationToken);

        if (record is null || record.RunId != runId)
        {
            throw new FindingVerificationReportNotFoundException(runId, reportId);
        }

        RunDetailDto? detail = await _authorityQueryService.GetRunDetailAsync(scope, runId, cancellationToken);
        Dictionary<string, Finding> findingsById = FindingVerificationReportProvenance.SourceFindings(scope, record, detail);

        FindingVerificationReportConfirmedRateSummary summary =
            FindingVerificationReportConfirmedRateCalculator.Compute(record.Results);

        List<FindingVerificationReportFindingRow> rows = record.Results
            .Select(result =>
            {
                findingsById.TryGetValue(result.FindingId, out Finding? finding);

                IReadOnlyList<FindingVerificationProvenance> provenance =
                    FindingVerificationReportProvenance.CollectForReport(
                        scope,
                        record,
                        finding,
                        detail?.FindingsSnapshot?.CreatedUtc ?? default,
                        receipt);

                string[] rendered = provenance
                    .Select(FindingVerificationReportProvenance.Format)
                    .Where(text => text is not null)
                    .Select(text => text!)
                    .ToArray();

                FindingVerificationProvenance? deterministic = provenance.FirstOrDefault(proof =>
                    proof.Method == VerificationMethodKind.DeterministicEvidence &&
                    proof.Independence == VerificationIndependenceKind.Independent);

                return new FindingVerificationReportFindingRow
                {
                    FindingId = result.FindingId,
                    Title = finding?.Title,
                    Severity = finding?.Severity.ToString(),
                    Status = result.Status.ToString(),
                    TraceText = result.TraceText,
                    VerificationProvenance = provenance.Count == 0 ? null : provenance,
                    IndependentVerification = rendered.Length == 0 ? null : string.Join(" ", rendered),
                    StandaloneEvidenceSentence =
                        FindingVerificationReportProvenance.FormatStandaloneEvidenceSentence(deterministic, finding),
                };
            })
            .ToList();

        DecisionGradeVerificationExportSection verification =
            DecisionGradeVerificationExportSectionBuilder.Build(findingsById.Values.ToList());

        return new FindingVerificationReportDocumentModel
        {
            ReportId = record.ReportId,
            RunId = record.RunId,
            SourceManifestHash = record.SourceManifestHash,
            ReportHash = record.ReportHash,
            VerificationFindingsSnapshotId = record.VerificationFindingsSnapshotId,
            CreatedUtc = record.CreatedUtc,
            Summary = summary,
            Findings = rows,
            DecisionGradeVerification = verification,
        };
    }

}
