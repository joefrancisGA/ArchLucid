using System.Diagnostics;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Findings;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;
using ArchLucid.Decisioning.Findings.Factories;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Manifest;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Runs.Orchestration.Pipeline.Stages;

/// <inheritdoc cref="IAuthorityPipelineFindingsStage" />
public sealed class AuthorityPipelineFindingsStage(
    IFindingsOrchestrator findingsOrchestrator,
    IFindingsSnapshotEvaluationConfidenceEnricher findingsSnapshotEvaluationConfidenceEnricher,
    IInsightDensityLlmJudge insightDensityLlmJudge,
    IAuthorityPipelineStagePersistence stagePersistence,
    IAuditService auditService,
    IIntegrationEventOutboxRepository integrationEventOutbox,
    IIntegrationEventPublisher integrationEventPublisher,
    IOptionsMonitor<IntegrationEventsOptions> integrationEventsOptions,
    IOptionsMonitor<PublicSiteOptions> publicSiteOptions,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService,
    ILogger<AuthorityPipelineFindingsStage> logger,
    IAgentResultRepository agentResultRepository,
    IArchitectureIntelligenceAuthorityFindingsContributor? authorityFindingsContributor = null,
    IFindingAnalysisContextBuilder? findingAnalysisContextBuilder = null,
    IArchitectureKnowledgeModelAccess? knowledgeModelAccess = null,
    IArchitectureRequestRepository? architectureRequestRepository = null,
    IEvidenceGraphMaterializer? evidenceGraphMaterializer = null,
    FindingSemanticSupportBandOverlayWriter? semanticSupportBandOverlayWriter = null,
    TimeProvider? timeProvider = null,
    IOptionsMonitor<AnalysisStageExecutionOptions>? reviewOptions = null,
    IEvidenceContradictionRetentionWorkPlanner? evidenceContradictionRetentionWorkPlanner = null,
    IEvidenceContradictionFindingsRetentionApplier? evidenceContradictionFindingsRetentionApplier = null,
    ConditionalRiskAcceptanceRunFindingsSeverityTouchNotifier? conditionalRiskAcceptanceRunFindingsSeverityTouchNotifier = null) : IAuthorityPipelineFindingsStage
{
    private readonly IFindingsOrchestrator _findingsOrchestrator =
        findingsOrchestrator ?? throw new ArgumentNullException(nameof(findingsOrchestrator));

    private readonly IFindingsSnapshotEvaluationConfidenceEnricher _findingsSnapshotEvaluationConfidenceEnricher =
        findingsSnapshotEvaluationConfidenceEnricher ??
        throw new ArgumentNullException(nameof(findingsSnapshotEvaluationConfidenceEnricher));

    private readonly IInsightDensityLlmJudge _insightDensityLlmJudge =
        insightDensityLlmJudge ?? throw new ArgumentNullException(nameof(insightDensityLlmJudge));

    private readonly IAuthorityPipelineStagePersistence _stagePersistence =
        stagePersistence ?? throw new ArgumentNullException(nameof(stagePersistence));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IIntegrationEventOutboxRepository _integrationEventOutbox =
        integrationEventOutbox ?? throw new ArgumentNullException(nameof(integrationEventOutbox));

    private readonly IIntegrationEventPublisher _integrationEventPublisher =
        integrationEventPublisher ?? throw new ArgumentNullException(nameof(integrationEventPublisher));

    private readonly IOptionsMonitor<IntegrationEventsOptions> _integrationEventsOptions =
        integrationEventsOptions ?? throw new ArgumentNullException(nameof(integrationEventsOptions));

    private readonly IOptionsMonitor<PublicSiteOptions> _publicSiteOptions =
        publicSiteOptions ?? throw new ArgumentNullException(nameof(publicSiteOptions));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly ILogger<AuthorityPipelineFindingsStage> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    private readonly IAgentResultRepository _agentResultRepository =
        agentResultRepository ?? throw new ArgumentNullException(nameof(agentResultRepository));

    private readonly IArchitectureIntelligenceAuthorityFindingsContributor? _authorityFindingsContributor =
        authorityFindingsContributor;

    private readonly IFindingAnalysisContextBuilder? _findingAnalysisContextBuilder = findingAnalysisContextBuilder;

    private readonly IArchitectureKnowledgeModelAccess? _knowledgeModelAccess = knowledgeModelAccess;

    private readonly IArchitectureRequestRepository? _architectureRequestRepository = architectureRequestRepository;

    private readonly IEvidenceGraphMaterializer? _evidenceGraphMaterializer = evidenceGraphMaterializer;

    private readonly FindingSemanticSupportBandOverlayWriter? _semanticSupportBandOverlayWriter =
        semanticSupportBandOverlayWriter;

    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    private readonly IEvidenceContradictionRetentionWorkPlanner? _evidenceContradictionRetentionWorkPlanner =
        evidenceContradictionRetentionWorkPlanner;

    private readonly IEvidenceContradictionFindingsRetentionApplier? _evidenceContradictionFindingsRetentionApplier =
        evidenceContradictionFindingsRetentionApplier;

    private readonly ConditionalRiskAcceptanceRunFindingsSeverityTouchNotifier? _conditionalRiskAcceptanceRunFindingsSeverityTouchNotifier =
        conditionalRiskAcceptanceRunFindingsSeverityTouchNotifier;

    /// <inheritdoc />
    public async Task ExecuteAsync(AuthorityPipelineContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        RunRecord run = context.Run;
        ScopeContext scope = context.Scope;

        FindingAnalysisContext? analysisContext = await TryBuildFindingAnalysisContextAsync(context, cancellationToken)
            .ConfigureAwait(false);

        _evidenceGraphMaterializer?.Materialize(context.GraphSnapshot!, analysisContext);

        if (_evidenceContradictionRetentionWorkPlanner is not null)
            await _evidenceContradictionRetentionWorkPlanner.TryEnqueueForAuthorityRunAsync(run, analysisContext, cancellationToken)
                .ConfigureAwait(false);

        FindingsSnapshot findingsSnapshot = await _findingsOrchestrator.GenerateFindingsSnapshotAsync(
            run.RunId,
            context.ContextSnapshot!.SnapshotId,
            context.GraphSnapshot!,
            cancellationToken,
            analysisContext);

        if (_evidenceContradictionFindingsRetentionApplier is not null)
        {
            await _evidenceContradictionFindingsRetentionApplier
                .ApplyQueuedRetentionAsync(findingsSnapshot, analysisContext, cancellationToken)
                .ConfigureAwait(false);
        }

        if (context.CaptureTopologyShadowInput)
            context.TopologyShadowAnalysisContext = analysisContext;

        if (_authorityFindingsContributor is not null)
        {
            IReadOnlyList<Finding> contributedFindings = await _authorityFindingsContributor
                .ContributeAsync(scope, run, cancellationToken)
                .ConfigureAwait(false);

            FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(
                findingsSnapshot,
                contributedFindings,
                _timeProvider);
        }

        string canonicalRunId = AnalysisRunIdCanonicalization.CanonicalRunIdForLookup(run.RunId.ToString());
        IReadOnlyList<AgentResult> agentResults =
            await AnalysisRunIdCanonicalization.LoadAgentResultsByRunIdAsync(
                _agentResultRepository,
                scope,
                canonicalRunId,
                useRollupProjection: false,
                cancellationToken,
                // The scope join reads the current Runs row, already written by this pipeline transaction.
                context.UnitOfWork.SupportsExternalTransaction ? context.UnitOfWork.Connection : null,
                context.UnitOfWork.SupportsExternalTransaction ? context.UnitOfWork.Transaction : null).ConfigureAwait(false);

        FindingsSnapshotWithheldMerger.MergeAgentWithheld(
            findingsSnapshot,
            agentResults ?? Array.Empty<AgentResult>());

        List<Finding> observedAgentFindings = [];
        foreach (AgentResult result in agentResults ?? Array.Empty<AgentResult>())
        {
            if (!Guid.TryParse(result.RunId, out Guid resultRun) || resultRun != run.RunId)
                continue;

            foreach (ArchitectureFinding finding in result.Findings)
            {
                if (finding?.InventoryVerification is not { } receipt ||
                    receipt.TenantId != scope.TenantId || receipt.WorkspaceId != scope.WorkspaceId ||
                    receipt.ProjectId != scope.ProjectId || receipt.RunId != run.RunId)
                    continue;

                observedAgentFindings.Add(FindingFactory.CreateFromAgentArchitectureFinding(finding, result));
            }
        }

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(findingsSnapshot, observedAgentFindings, _timeProvider);

        try
        {
            await _findingsSnapshotEvaluationConfidenceEnricher.TryEnrichAsync(findingsSnapshot, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(
                    ex,
                    "Findings snapshot evaluation confidence enrichment failed for RunId={RunId}; snapshot persisted without enrichment.",
                    run.RunId);
            }
        }

        try
        {
            InsightDensityLlmJudgeApplyResult judgeResult = await _insightDensityLlmJudge
                .ApplyToFindingsAsync(findingsSnapshot.Findings, cancellationToken);

            ApplyJudgeTelemetry(findingsSnapshot, judgeResult);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(
                    ex,
                    "Insight-density engine judge failed for RunId={RunId}; snapshot persisted without judge enrichment.",
                    run.RunId);
            }
        }

        if (run.FindingsSnapshotId is null && run.TenantId == scope.TenantId && run.WorkspaceId == scope.WorkspaceId
            && run.ScopeProjectId == scope.ProjectId && context.GraphSnapshot is { } sourceGraph)
        {
            AuthorityFindingGraphSelfCheck.Record(scope, run.RunId, findingsSnapshot, sourceGraph, _timeProvider.GetUtcNow());
        }

        context.FindingsSnapshot = findingsSnapshot;
        if (context.DeferSnapshotsForInlinePublication)
            return;

        if (context.UsesDurableRecovery && reviewOptions?.CurrentValue.EnablePreSealFindingConflictReview == true &&
            run.FindingsSnapshotId is null && PreSealFindingConflictReviewService.HasConflict(findingsSnapshot))
        {
            context.PreSealFindingsDraftId = findingsSnapshot.FindingsSnapshotId;
            return;
        }

        await PersistPreparedFindingsAsync(context, cancellationToken);
    }

    public async Task PersistPreparedFindingsAsync(AuthorityPipelineContext context, CancellationToken cancellationToken)
    {
        RunRecord run = context.Run;
        ScopeContext scope = context.Scope;
        FindingsSnapshot findingsSnapshot = context.FindingsSnapshot!;
        cancellationToken.ThrowIfCancellationRequested();
        await _stagePersistence.SaveFindingsAsync(findingsSnapshot, context.UnitOfWork, cancellationToken);

        if (_semanticSupportBandOverlayWriter is not null)
        {
            // Overlay rows reference the finding rows that were just saved in this transaction.
            await _semanticSupportBandOverlayWriter
                .PersistSnapshotOverlaysAsync(
                    findingsSnapshot.FindingsSnapshotId,
                    scope,
                    findingsSnapshot.Findings,
                    cancellationToken,
                    context.UnitOfWork)
                .ConfigureAwait(false);
        }

        RecordFindingsProducedForMetrics(findingsSnapshot);

        cancellationToken.ThrowIfCancellationRequested();
        run.FindingsSnapshotId = findingsSnapshot.FindingsSnapshotId;
        await _stagePersistence.UpdateRunAsync(run, context.UnitOfWork, cancellationToken);

        if (findingsSnapshot.GenerationStatus == FindingsSnapshotGenerationStatus.Complete)
        {
            if (_semanticSupportBandOverlayWriter is not null)
            {
                await _semanticSupportBandOverlayWriter
                    .FreezeSnapshotOverlaysAsync(findingsSnapshot.FindingsSnapshotId, scope, cancellationToken, context.UnitOfWork)
                    .ConfigureAwait(false);
            }

            await _auditService.LogAsync(
                new AuditEvent
                {
                    EventType = AuditEventTypes.FindingsSnapshotSealed,
                    RunId = run.RunId,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId,
                    DataJson = JsonSerializer.Serialize(
                        new
                        {
                            findingsSnapshotId = findingsSnapshot.FindingsSnapshotId.ToString("D"),
                            findingsSnapshot.SchemaVersion,
                            findingsCount = findingsSnapshot.Findings.Count,
                            generationStatus = findingsSnapshot.GenerationStatus.ToString(),
                        },
                        AuditJsonSerializationOptions.Instance),
                },
                context.UnitOfWork,
                cancellationToken);

            if (_conditionalRiskAcceptanceRunFindingsSeverityTouchNotifier is not null)
            {
                await _conditionalRiskAcceptanceRunFindingsSeverityTouchNotifier.NotifyAfterFindingsSealedAsync(
                    scope,
                    run,
                    findingsSnapshot,
                    cancellationToken);
            }

            await FindingsIntegrationEventPublishing.TryPublishHighSeverityCapturedAsync(
                _integrationEventOutbox,
                _integrationEventPublisher,
                _integrationEventsOptions,
                _logger,
                findingsSnapshot,
                scope,
                _authorityQueryService,
                _manifestHashService,
                _publicSiteOptions.CurrentValue.BaseUrl,
                run.ArchitectureId,
                run.GoldenManifestId,
                context.UnitOfWork.SupportsExternalTransaction ? context.UnitOfWork.Connection : null,
                context.UnitOfWork.SupportsExternalTransaction ? context.UnitOfWork.Transaction : null,
                cancellationToken);
        }
    }

    private static void ApplyJudgeTelemetry(FindingsSnapshot snapshot, InsightDensityLlmJudgeApplyResult judgeResult)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(judgeResult);

        if (judgeResult.SkippedByCap <= 0
            && judgeResult.JudgeConfiguredCap is null
            && judgeResult.JudgeEffectiveCap is null)
        {
            return;
        }

        snapshot.InsightDensityCuration ??= new InsightDensityCurationSummary();

        if (judgeResult.SkippedByCap > 0)
        {
            snapshot.InsightDensityCuration.JudgeSkippedByCap = judgeResult.SkippedByCap;
        }

        if (judgeResult.JudgeConfiguredCap is not null && judgeResult.JudgeEffectiveCap is not null)
        {
            snapshot.InsightDensityCuration.JudgeConfiguredCap = judgeResult.JudgeConfiguredCap;
            snapshot.InsightDensityCuration.JudgeEffectiveCap = judgeResult.JudgeEffectiveCap;
        }
    }

    private static void RecordFindingsProducedForMetrics(FindingsSnapshot snapshot)
    {
        List<Finding> rollupFindings = AuthorityFindingRollupFilter.ForAuthorityRollup(snapshot.Findings);

        if (rollupFindings.Count == 0)
            return;

        foreach (IGrouping<FindingSeverity, Finding> group in rollupFindings.GroupBy(static f => f.Severity))
        {
            TagList tags = new() { { "severity", group.Key.ToString() } };

            ArchLucidInstrumentation.FindingsProducedTotal.Add(group.Count(), tags);
        }
    }

    private async Task<FindingAnalysisContext?> TryBuildFindingAnalysisContextAsync(
        AuthorityPipelineContext context,
        CancellationToken cancellationToken)
    {
        if (_findingAnalysisContextBuilder is null || context.ContextSnapshot is null)
            return null;

        ArchitectureKnowledgeModel? knowledgeModel = null;

        if (_knowledgeModelAccess is not null)
        {
            knowledgeModel = await _knowledgeModelAccess
                .GetForLoadedRunAsync(context.Scope, context.Run, cancellationToken)
                .ConfigureAwait(false);
        }

        ArchitectureRequest? request = null;

        if (_architectureRequestRepository is not null
            && !string.IsNullOrWhiteSpace(context.Run.ArchitectureRequestId))
        {
            request = await _architectureRequestRepository
                .GetByIdAsync(context.Run.ArchitectureRequestId, cancellationToken)
                .ConfigureAwait(false);
        }

        return await _findingAnalysisContextBuilder
            .BuildForLoadedRunAsync(
                context.Scope,
                context.Run,
                context.ContextSnapshot,
                knowledgeModel,
                request,
                cancellationToken)
            .ConfigureAwait(false);
    }
}
