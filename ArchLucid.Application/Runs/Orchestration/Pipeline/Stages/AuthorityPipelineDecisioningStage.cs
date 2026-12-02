using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs.Feasibility;
using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Decisioning;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Core.Authority;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;
using ArchLucid.Decisioning.Services;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
namespace ArchLucid.Application.Runs.Orchestration.Pipeline.Stages;

/// <inheritdoc cref="IAuthorityPipelineDecisioningStage" />
public sealed class AuthorityPipelineDecisioningStage(
    IDecisionEngine decisionEngine,
    IAuthorityPipelineStagePersistence stagePersistence,
    IAuthorityClosedLoopStrengtheningPass closedLoopStrengtheningPass,
    IClosedLoopStrengtheningScoreSyncService closedLoopScoreSyncService,
    IManifestHashService manifestHashService,
    IOptionsMonitor<AuthorityPipelineOptions> authorityPipelineOptions,
    ILogger<AuthorityPipelineDecisioningStage> logger,
    IDecisionIntakeTrailProvider intakeTrailProvider,
    IAuthorityPipelineFindingsStage? findingsStage = null,
    IRecommendationRepository? recommendations = null,
    TimeProvider? timeProvider = null) : IAuthorityPipelineDecisioningStage
{
    private readonly IDecisionEngine _decisionEngine =
        decisionEngine ?? throw new ArgumentNullException(nameof(decisionEngine));

    private readonly IAuthorityPipelineStagePersistence _stagePersistence =
        stagePersistence ?? throw new ArgumentNullException(nameof(stagePersistence));

    private readonly IAuthorityClosedLoopStrengtheningPass _closedLoopStrengtheningPass =
        closedLoopStrengtheningPass ?? throw new ArgumentNullException(nameof(closedLoopStrengtheningPass));

    private readonly IClosedLoopStrengtheningScoreSyncService _closedLoopScoreSyncService =
        closedLoopScoreSyncService ?? throw new ArgumentNullException(nameof(closedLoopScoreSyncService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly IOptionsMonitor<AuthorityPipelineOptions> _authorityPipelineOptions =
        authorityPipelineOptions ?? throw new ArgumentNullException(nameof(authorityPipelineOptions));

    private readonly ILogger<AuthorityPipelineDecisioningStage> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task ExecuteAsync(AuthorityPipelineContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        RunRecord run = context.Run;
        ScopeContext scope = context.Scope;

        EnforceFindingsReadyForDecisioning(context.FindingsSnapshot!, run.RunId);

        AuthorityClosedLoopPublication? publication = null;

        if (context.DeferSnapshotsForInlinePublication)
        {
            publication = await _closedLoopStrengtheningPass.PrepareInlinePublicationAsync(
                scope, run, context.Request, context.UnitOfWork, cancellationToken);

            if (publication is not null)
            {
                FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(
                    context.FindingsSnapshot!, publication.Result.ProductFindings, timeProvider ?? TimeProvider.System);
                EnforceFindingsReadyForDecisioning(context.FindingsSnapshot!, run.RunId);
            }
        }

        TransparencyTrail? intakeTrail = await intakeTrailProvider
            .TryGetTransparencyTrailForLoadedRunAsync(scope, ArchitectureRequestIntakeTrailProvider.ToHeader(run), cancellationToken);
        (ManifestDocument manifest, DecisionTraceDto trace) = await _decisionEngine.DecideWithIntakeTrailAsync(
            run.RunId,
            context.ContextSnapshot!.SnapshotId,
            context.GraphSnapshot!,
            context.FindingsSnapshot!,
            intakeTrail,
            cancellationToken);

        ApplyScope(trace, scope);
        ApplyScope(manifest, scope);

        if (context.DeferSnapshotsForInlinePublication)
        {
            if (publication is not null)
                _closedLoopStrengtheningPass.MergePreparedPublication(manifest, publication);
        }
        else
        {
            await _stagePersistence.SaveTraceAsync(trace, context.UnitOfWork, cancellationToken);
            await _closedLoopStrengtheningPass.TryStrengthenManifestAsync(
                scope, run, context.Request, manifest, cancellationToken, context.UnitOfWork);
        }

        if (context.FindingsSnapshot is not null && context.GraphSnapshot is not null)
        {
            ClosedLoopStrengtheningScoreSyncResult scoreSyncResult = _closedLoopScoreSyncService.SyncScoreSignals(
                manifest,
                context.GraphSnapshot,
                context.FindingsSnapshot)
                ?? new ClosedLoopStrengtheningScoreSyncResult();

            if (!context.DeferSnapshotsForInlinePublication && (scoreSyncResult.ProjectedFindingCount > 0
                || scoreSyncResult.EnrichedGraphNodeCount > 0
                || scoreSyncResult.MutedRequiredCapabilityFinding
                || scoreSyncResult.UpdatedRequiredCapabilityFinding))
            {
                await _stagePersistence.SaveFindingsAsync(
                    context.FindingsSnapshot,
                    context.UnitOfWork,
                    cancellationToken);

                await _stagePersistence.SaveGraphAsync(
                    context.GraphSnapshot,
                    scope,
                    context.UnitOfWork,
                    cancellationToken);
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Closed-loop score sync for run {RunId}: projected {ProjectedFindingCount} finding(s), "
                    + "enriched {EnrichedGraphNodeCount} graph node(s), mutedCapability={MutedCapability}, "
                    + "updatedCapability={UpdatedCapability}.",
                    run.RunId,
                    scoreSyncResult.ProjectedFindingCount,
                    scoreSyncResult.EnrichedGraphNodeCount,
                    scoreSyncResult.MutedRequiredCapabilityFinding,
                    scoreSyncResult.UpdatedRequiredCapabilityFinding);
            }
        }

        if (context.DeferSnapshotsForInlinePublication)
        {
            if (findingsStage is null)
                throw new InvalidOperationException("Authority findings persistence is not registered.");

            FindingsSnapshot snapshot = context.FindingsSnapshot!;
            EnforceFindingsReadyForDecisioning(snapshot, run.RunId);

            if (publication is not null && !string.IsNullOrWhiteSpace(run.GovernanceScopeJson))
                run.GovernanceScopeJson = PolicyPackAssignmentOutcomeRecorder.ApplyOutcomes(
                    run.GovernanceScopeJson, snapshot.Findings, snapshot);

            await _stagePersistence.SaveGraphAsync(context.GraphSnapshot!, scope, context.UnitOfWork, cancellationToken);
            run.GraphSnapshotId = context.GraphSnapshot!.GraphSnapshotId;
            await findingsStage.PersistPreparedFindingsAsync(context, cancellationToken);
            await _stagePersistence.SaveTraceAsync(trace, context.UnitOfWork, cancellationToken);

            if (publication is not null)
                await PersistRecommendationsAsync(context, publication.Result.ProductRecommendations, cancellationToken);
        }

        // Artifact generators can use the draft hash. Persist only the final sealed manifest.
        manifest.ManifestHash = _manifestHashService.ComputeHash(manifest);

        context.Manifest = manifest;
        context.Trace = trace;

        if (trace is not RuleAuditTraceDto)
            throw new InvalidOperationException("Expected a RuleAudit trace (authority pipeline).");
    }

    private async Task PersistRecommendationsAsync(
        AuthorityPipelineContext context, IReadOnlyList<RecommendationRecord> records, CancellationToken cancellationToken)
    {
        if (records.Count == 0)
            return;

        if (recommendations is null)
            throw new InvalidOperationException("Authority recommendation persistence is not registered.");

        foreach (RecommendationRecord record in records)
        {
            ScopeContext scope = context.Scope;

            if (record.RunId != context.Run.RunId || record.TenantId != scope.TenantId ||
                record.WorkspaceId != scope.WorkspaceId || record.ProjectId != scope.ProjectId)
                throw new InvalidOperationException("Authority publication cannot write a recommendation outside its run scope.");

            if (context.UnitOfWork.SupportsExternalTransaction)
                await recommendations.UpsertInTransactionAsync(record, context.UnitOfWork.Connection,
                    context.UnitOfWork.Transaction, cancellationToken);
            else
                await recommendations.UpsertAsync(record, cancellationToken);
        }
    }

    internal void EnforceFindingsReadyForDecisioning(FindingsSnapshot snapshot, Guid runId)
    {
        if (snapshot is null)
            throw new ArgumentNullException(nameof(snapshot));

        if (AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(snapshot))
            throw new InvalidOperationException(AuthorityAnalysisCoverage.EvidenceConflictMessage);

        AuthorityPipelineOptions opts = _authorityPipelineOptions.CurrentValue;

        if (snapshot.GenerationStatus == FindingsSnapshotGenerationStatus.Failed)
            throw new InvalidOperationException(
                $"Findings snapshot generation failed for all engines (RunId={runId:D}); aborting authority decisioning.");

        if (AuthorityAnalysisCoverage.IsPartiallyComplete(snapshot))
        {
            bool blocking = AuthorityAnalysisCoverage.HasCommitBlockingFailures(snapshot);

            if (blocking || opts.HaltOnPartialFindings)
            {
                // Log stable engine identity only. Failure messages can contain private evidence;
                // never surface them in CI diagnostics or public problem responses.

                if (_logger.IsEnabled(LogLevel.Error))
                {
                    foreach (FindingEngineFailure failedEngine in snapshot.EngineFailures)
                    {
                        _logger.LogError(
                            "Authority findings incomplete: RunId={RunId} EngineType={EngineType} Category={Category} ExceptionType={ExceptionType} CommitBlocking={CommitBlocking}",
                            runId,
                            failedEngine.EngineType,
                            failedEngine.Category,
                            failedEngine.ExceptionType,
                            FindingEngineFailureCommitClassifier.IsCommitBlocking(failedEngine));
                    }
                }

                throw new InvalidOperationException(
                    $"Findings snapshot is only partially complete (RunId={runId:D}); authority pipeline halts before decisioning when a safety-critical engine failed or AuthorityPipeline:HaltOnPartialFindings is true.");
            }

            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(
                    "Authority pipeline continuing decisioning with degraded finding coverage: RunId={RunId}, FailedEngineCount={FailedEngineCount}",
                    runId,
                    snapshot.EngineFailures.Count);
            }
        }
    }

    private static void ApplyScope(DecisionTraceDto trace, ScopeContext scope)
    {
        if (trace is not RuleAuditTraceDto ruleAuditTrace)
            throw new InvalidOperationException("Expected a RuleAudit trace (authority pipeline).");

        RuleAuditTracePayload audit = ruleAuditTrace.RuleAudit;
        audit.TenantId = scope.TenantId;
        audit.WorkspaceId = scope.WorkspaceId;
        audit.ProjectId = scope.ProjectId;
    }

    private static void ApplyScope(ManifestDocument manifest, ScopeContext scope)
    {
        manifest.TenantId = scope.TenantId;
        manifest.WorkspaceId = scope.WorkspaceId;
        manifest.ProjectId = scope.ProjectId;
    }
}
