using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Application.Integrations.Itsm.Outbound;
using ArchLucid.Application.Tenancy;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Jobs;

/// <summary>
///     Loads run detail from persistence and runs DOCX export pipelines for queued work units.
/// </summary>
/// <remarks>
///     <paramref name="workUnitScopeResolver"/> is optional so stale PR tips keep compiling after the
///     scope-resolver DI dependency landed (FND-061 CS7036). Hosted DI still injects the real resolver;
///     omitted resolvers fail closed on <see cref="ExecuteAsync"/>.
/// </remarks>
public sealed class BackgroundJobWorkUnitExecutor(
    IRunDetailQueryService runDetailQuery,
    IArchitectureAnalysisService architectureAnalysisService,
    IArchitectureAnalysisDocxExportService docxExportService,
    IArchitectureAnalysisConsultingDocxExportService consultingDocxExportService,
    IAuditService auditService,
    IRunExportAuditService runExportAuditService,
    ITenantDeletionService tenantDeletionService,
    IItsmOutboundIssueCreationService itsmOutboundIssueCreationService,
    IFindingVerificationService findingVerificationService,
    IBackgroundJobWorkUnitScopeResolver? workUnitScopeResolver = null) : IBackgroundJobWorkUnitExecutor
{
    private readonly IRunDetailQueryService _runDetailQuery = runDetailQuery ?? throw new ArgumentNullException(nameof(runDetailQuery));

    private readonly IArchitectureAnalysisService _architectureAnalysisService =
        architectureAnalysisService ?? throw new ArgumentNullException(nameof(architectureAnalysisService));

    private readonly IArchitectureAnalysisDocxExportService
        _docxExportService = docxExportService ?? throw new ArgumentNullException(nameof(docxExportService));

    private readonly IArchitectureAnalysisConsultingDocxExportService _consultingDocxExportService =
        consultingDocxExportService ?? throw new ArgumentNullException(nameof(consultingDocxExportService));

    private readonly IAuditService _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IRunExportAuditService _runExportAuditService =
        runExportAuditService ?? throw new ArgumentNullException(nameof(runExportAuditService));

    private readonly ITenantDeletionService _tenantDeletionService =
        tenantDeletionService ?? throw new ArgumentNullException(nameof(tenantDeletionService));

    private readonly IItsmOutboundIssueCreationService _itsmOutboundIssueCreationService =
        itsmOutboundIssueCreationService ?? throw new ArgumentNullException(nameof(itsmOutboundIssueCreationService));

    private readonly IFindingVerificationService _findingVerificationService =
        findingVerificationService ?? throw new ArgumentNullException(nameof(findingVerificationService));

    private readonly IBackgroundJobWorkUnitScopeResolver _workUnitScopeResolver =
        workUnitScopeResolver ?? MissingBackgroundJobWorkUnitScopeResolver.Instance;

    public async Task<BackgroundJobFile> ExecuteAsync(BackgroundJobWorkUnit workUnit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(workUnit);
        ScopeContext jobScope = await _workUnitScopeResolver.ResolveAsync(workUnit, cancellationToken).ConfigureAwait(false);

        using (AmbientScopeContext.Push(jobScope))
        {
            return workUnit switch
            {
                AnalysisReportDocxWorkUnit w => await ExecuteAnalysisReportDocxAsync(w, cancellationToken),
                ConsultingDocxWorkUnit w => await ExecuteConsultingDocxAsync(w, cancellationToken),
                TenantDeletionWorkUnit w => await ExecuteTenantDeletionAsync(w, cancellationToken),
                ItsmOutboundCreateWorkUnit w => await ExecuteItsmOutboundCreateAsync(w, cancellationToken),
                FindingVerificationWorkUnit w => await ExecuteFindingVerificationAsync(w, cancellationToken),
                _ => throw new InvalidOperationException($"Unsupported background job work unit: {workUnit.GetType().Name}.")
            };
        }
    }

    private async Task<BackgroundJobFile> ExecuteTenantDeletionAsync(TenantDeletionWorkUnit unit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(unit.Payload);
        TenantDeletionResult result = await _tenantDeletionService.DeleteTenantAsync(
                unit.Payload.TenantId,
                new TenantDeletionInvocation
                {
                    ActorUserId = unit.Payload.RequestedByUserId,
                    ActorUserName = unit.Payload.RequestedByUserName,
                    CorrelationId = unit.Payload.CorrelationId
                },
                cancellationToken)
            .ConfigureAwait(false);

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(result);

        return new BackgroundJobFile("tenant-deletion-result.json", "application/json", bytes);
    }

    private async Task<BackgroundJobFile> ExecuteItsmOutboundCreateAsync(
        ItsmOutboundCreateWorkUnit unit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(unit.Payload);

        ItsmOutboundCreateJobPayload payload = unit.Payload;
        ScopeContext scope = ItsmOutboundCreateJobProcessor.ToScopeContext(payload);

        ItsmOutboundIssueCreationResult result = await _itsmOutboundIssueCreationService
            .TryCreateForFindingAsync(payload.Provider, scope, payload.FindingId, cancellationToken)
            .ConfigureAwait(false);

        foreach (AuditEvent auditEvent in result.AuditEvents)
            await _auditService.LogAsync(auditEvent, cancellationToken).ConfigureAwait(false);

        // Keep the terminal outcome and any known external key without asking the queue to replay the write.
        return ItsmOutboundCreateJobProcessor.ToResultFile(ItsmOutboundCreateJobProcessor.ToJobResult(result, payload.Provider));
    }

    private async Task<BackgroundJobFile> ExecuteFindingVerificationAsync(
        FindingVerificationWorkUnit unit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(unit.Payload);

        FindingVerificationJobPayload payload = unit.Payload;
        ScopeContext scope = new()
        {
            TenantId = payload.TenantId,
            WorkspaceId = payload.WorkspaceId,
            ProjectId = payload.ProjectId,
        };

        CreateFindingVerificationReportRequest request = new()
        {
            VerificationFindingsSnapshotId = payload.VerificationFindingsSnapshotId,
        };

        FindingVerificationCreateReportResult result = await _findingVerificationService.CreateReportAsync(
                scope,
                payload.RunId,
                request,
                payload.TriggeredByUserId,
                cancellationToken)
            .ConfigureAwait(false);

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(result.Response);

        return new BackgroundJobFile("finding-verification-report.json", "application/json", bytes);
    }

    private async Task<BackgroundJobFile> ExecuteAnalysisReportDocxAsync(AnalysisReportDocxWorkUnit unit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(unit.Payload);
        ArchitectureAnalysisRequest request = unit.Payload.ToAnalysisRequest();
        ArchitectureRunDetail? detail = await _runDetailQuery.GetRunDetailAsync(unit.Payload.RunId, cancellationToken);

        if (detail is null)
            throw new InvalidOperationException($"Run '{unit.Payload.RunId}' was not found.");
        request.PreloadedRunDetail = detail;
        byte[] bytes = await _docxExportService.GenerateDocxAsync(await _architectureAnalysisService.BuildAsync(request, cancellationToken), cancellationToken);
        await RecordAsyncDocxExportAsync(
            unit.Payload.RunId,
            RunExportAuditNames.AnalysisReportDocxAsync,
            unit.FileName,
            detail.Run.CurrentManifestVersion,
            detail.Run.GoldenManifestId,
            BackgroundJobDocxExportAuditMapper.FromAnalysisPayload(unit.Payload),
            bytes.Length,
            templateProfile: null,
            cancellationToken);
        return new BackgroundJobFile(unit.FileName, unit.ContentType, bytes);
    }

    private async Task<BackgroundJobFile> ExecuteConsultingDocxAsync(ConsultingDocxWorkUnit unit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(unit.Payload);
        ConsultingDocxJobPayload p = unit.Payload;
        ArchitectureAnalysisRequest analysisRequest = new()
        {
            RunId = p.RunId,
            IncludeEvidence = p.IncludeEvidence,
            IncludeExecutionTraces = p.IncludeExecutionTraces,
            IncludeManifest = p.IncludeManifest,
            IncludeDiagram = p.IncludeDiagram,
            IncludeSummary = true,
            IncludeDeterminismCheck = p.IncludeDeterminismCheck,
            DeterminismIterations = p.DeterminismIterations,
            IncludeManifestCompare = p.IncludeManifestCompare,
            CompareManifestVersion = p.CompareManifestVersion,
            IncludeAgentResultCompare = p.IncludeAgentResultCompare,
            CompareRunId = p.CompareRunId
        };
        ArchitectureRunDetail? detail = await _runDetailQuery.GetRunDetailAsync(p.RunId, cancellationToken);

        if (detail is null)
            throw new InvalidOperationException($"Run '{p.RunId}' was not found.");
        analysisRequest.PreloadedRunDetail = detail;
        ArchitectureAnalysisReport report = await _architectureAnalysisService.BuildAsync(analysisRequest, cancellationToken);

        ConsultingDocxExportBranding? branding = ConsultingDocxExportBrandingMapper.TryCreate(
            p.ReviewBoardWhitelabelFirmDisplayName,
            p.ReviewBoardWhitelabelClientEngagementTitle,
            p.ReviewBoardWhitelabelLogoBase64,
            out string? brandingError);

        if (brandingError is not null)
            throw new InvalidOperationException(brandingError);

        byte[] bytes = await _consultingDocxExportService.GenerateDocxAsync(report, branding, cancellationToken);
        await RecordAsyncDocxExportAsync(
            p.RunId,
            RunExportAuditNames.AnalysisReportConsultingDocxAsync,
            unit.FileName,
            detail.Run.CurrentManifestVersion,
            detail.Run.GoldenManifestId,
            BackgroundJobDocxExportAuditMapper.FromConsultingPayload(p),
            bytes.Length,
            templateProfile: p.TemplateProfile,
            cancellationToken);
        return new BackgroundJobFile(unit.FileName, unit.ContentType, bytes);
    }

    private async Task RecordAsyncDocxExportAsync(
        string runId,
        string exportType,
        string fileName,
        string? manifestVersion,
        Guid? manifestId,
        PersistedAnalysisExportRequest analysisRequest,
        int byteCount,
        string? templateProfile,
        CancellationToken cancellationToken)
    {
        await _runExportAuditService.RecordAsync(
            runId,
            exportType,
            RunExportAuditNames.FormatDocx,
            fileName,
            templateProfile,
            templateProfileDisplayName: null,
            wasAutoSelected: false,
            resolutionReason: RunExportAuditNames.ResolutionAsyncBackgroundJob,
            manifestVersion,
            analysisRequest,
            notes: $"byteCount={byteCount}",
            emitArchitectureDocxExportGeneratedAudit: true,
            manifestId,
            cancellationToken);
    }

    /// <summary>
    ///     Fail-closed stand-in when tests omit the resolver after the DI dependency was added.
    /// </summary>
    private sealed class MissingBackgroundJobWorkUnitScopeResolver : IBackgroundJobWorkUnitScopeResolver
    {
        public static MissingBackgroundJobWorkUnitScopeResolver Instance { get; } = new();

        public Task<ScopeContext> ResolveAsync(
            BackgroundJobWorkUnit workUnit,
            CancellationToken cancellationToken = default)
        {
            _ = workUnit;
            _ = cancellationToken;
            throw new InvalidOperationException(
                "IBackgroundJobWorkUnitScopeResolver was not provided to BackgroundJobWorkUnitExecutor.");
        }
    }
}
