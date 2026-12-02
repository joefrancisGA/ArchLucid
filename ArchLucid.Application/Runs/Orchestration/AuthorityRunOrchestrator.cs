using System.Diagnostics;

using ArchLucid.Application.Agents;
using ArchLucid.Application.Analysis;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Core.Agents;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authority;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Runs.Orchestration;

/// <summary>
///     Legacy SQL-backed authority pipeline coordinating ingestion, knowledge graph, findings, decisioning, artifact synthesis,
///     audit, and post-commit retrieval indexing. Registered in host composition as the implementation behind the
///     application-layer <c>IAuthorityRunOrchestrator</c> port.
/// </summary>
public sealed partial class AuthorityRunOrchestrator(
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    IScopeContextProvider scopeContextProvider,
    IAuditService auditService,
    IRunRepository runRepository,
    IAuthorityPipelineStagesExecutionDriver authorityPipelineStagesExecutionDriver,
    IAuthorityCommittedPipelineFinalizer authorityCommittedPipelineFinalizer,
    IAuthorityPipelineWorkRepository authorityPipelineWorkRepository,
    IAsyncAuthorityPipelineModeResolver asyncAuthorityPipelineModeResolver,
    IOptionsMonitor<AuthorityPipelineOptions> authorityPipelineOptions,
    ITenantAuthorityPipelineConcurrencyGate tenantAuthorityPipelineConcurrencyGate,
    IRunStateTransitionService runStateTransitionService,
    IAgentModelAliasRegistry agentModelAliasRegistry,
    IRunCreatePinOrchestrator runCreatePinOrchestrator,
    IExecuteTimeCareerPostureCaptureService careerPostureCaptureService,
    ILogger<AuthorityRunOrchestrator> logger,
    IOptionsMonitor<AnalysisStageExecutionOptions>? executionOptions = null,
    TimeProvider? timeProvider = null,
    IRunStageOutcomesRepository? stageOutcomesRepository = null,
    AuthorityRecoveryPipeline? durableRecovery = null) : IAuthorityRunOrchestrator
{
    private readonly TimeProvider _analysisClock = timeProvider ?? TimeProvider.System;

    private AnalysisExecutionBudget BeginAnalysisBudget(TimeSpan timeout, CancellationToken caller) =>
        new(executionOptions?.CurrentValue ?? new AnalysisStageExecutionOptions(), _analysisClock, timeout, caller);

    private async Task RecordTerminatedStageOutcomesAsync(AuthorityPipelineContext? context)
    {
        if (context is null || stageOutcomesRepository is null)
            return;

        using CancellationTokenSource cleanup = new(TimeSpan.FromSeconds(5), _analysisClock);

        try
        {
            // The stage transaction has ended. Persist failure facts only, not successes rolled back with their outputs.

            foreach (StageTimelineSummary stage in context.TerminalStageTimeline)
            {
                if (stage.OutcomeStatus is AnalysisStageOutcome.Succeeded or AnalysisStageOutcome.CheckpointReused)
                    continue;

                if (stage.OutcomeStatus == AnalysisStageOutcome.NotStarted &&
                    AuthorityPipelineStageCheckpoint.IsComplete(context.Run, stage.StageName))
                    continue;

                await stageOutcomesRepository.RecordStageStartedAsync(context.Run.RunId, stage.StageName, stage.StartedUtc, cleanup.Token);
                await stageOutcomesRepository.RecordStageCompletedAsync(context.Run.RunId, stage.StageName,
                    stage.OutcomeStatus, stage.CompletedUtc ?? stage.StartedUtc, cleanup.Token);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not record rolled-back stage outcomes for RunId={RunId}.", context.Run.RunId);
        }
    }

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IAuthorityPipelineStagesExecutionDriver _authorityPipelineStagesExecutionDriver =
        authorityPipelineStagesExecutionDriver
        ?? throw new ArgumentNullException(nameof(authorityPipelineStagesExecutionDriver));

    private readonly IAuthorityCommittedPipelineFinalizer _authorityCommittedPipelineFinalizer =
        authorityCommittedPipelineFinalizer
        ?? throw new ArgumentNullException(nameof(authorityCommittedPipelineFinalizer));

    private readonly ITenantAuthorityPipelineConcurrencyGate _tenantAuthorityPipelineConcurrencyGate =
        tenantAuthorityPipelineConcurrencyGate
        ?? throw new ArgumentNullException(nameof(tenantAuthorityPipelineConcurrencyGate));

    private readonly IRunStateTransitionService _runStateTransitionService =
        runStateTransitionService ?? throw new ArgumentNullException(nameof(runStateTransitionService));

    private readonly IAgentModelAliasRegistry _agentModelAliasRegistry =
        agentModelAliasRegistry ?? throw new ArgumentNullException(nameof(agentModelAliasRegistry));

    private readonly IRunCreatePinOrchestrator _runCreatePinOrchestrator =
        runCreatePinOrchestrator ?? throw new ArgumentNullException(nameof(runCreatePinOrchestrator));

    /// <remarks>
    ///     Persists the run under the current <see cref="ScopeContext" />, records telemetry tags, then chooses one of two
    ///     paths: (1) <em>deferred queue</em> — when <see cref="IAsyncAuthorityPipelineModeResolver" /> requests queueing and
    ///     <paramref name="evidenceBundleIdForDeferredWork" /> is non-empty, enqueues outbox payload and returns early after
    ///     commit; or (2) <em>inline execution</em> — runs
    ///     <see cref="IAuthorityPipelineStagesExecutionDriver.ExecuteStagesAsync" /> and
    ///     <see cref="IAuthorityCommittedPipelineFinalizer.FinalizeAsync" /> in-process. Pipeline duration is bounded by
    ///     <see cref="AuthorityPipelineOptions.PipelineTimeout" /> via a linked cancellation token (timeout surfaces as
    ///     <see cref="OperationCanceledException" /> filtered against caller cancellation).
    /// </remarks>
    public async Task<RunRecord> ExecuteAsync(
        ContextIngestionRequest request,
        CancellationToken cancellationToken = default,
        string? evidenceBundleIdForDeferredWork = null,
        IArchLucidUnitOfWork? enlistUnitOfWork = null)
    {
        bool callerOwnsUnitOfWork = enlistUnitOfWork is not null;
        IArchLucidUnitOfWork uow = enlistUnitOfWork ?? await unitOfWorkFactory.CreateAsync(cancellationToken);

        try
        {
            return await ExecuteCoreAsync(
                request,
                cancellationToken,
                evidenceBundleIdForDeferredWork,
                uow,
                callerOwnsUnitOfWork);
        }
        finally
        {
            if (!callerOwnsUnitOfWork)
                await uow.DisposeAsync();
        }
    }

    private async Task SaveRunWithTransientRetryAsync(RunRecord run, IArchLucidUnitOfWork uow, CancellationToken ct)
    {
        await OrchestratorTransientDbRetry.ExecuteAsync(
            async token =>
            {
                if (uow.SupportsExternalTransaction)
                    await _runRepository.SaveAsync(run, token, uow.Connection, uow.Transaction);
                else
                    await _runRepository.SaveAsync(run, token);
            },
            ct);
    }

    private async Task UpdateRunWithTransientRetryAsync(RunRecord run, IArchLucidUnitOfWork uow, CancellationToken ct)
    {
        await OrchestratorTransientDbRetry.ExecuteAsync(
            async token =>
            {
                if (uow.SupportsExternalTransaction)
                    await _runRepository.UpdateAsync(run, token, uow.Connection, uow.Transaction);
                else
                    await _runRepository.UpdateAsync(run, token);
            },
            ct);
    }

    private async Task<RunRecord> ResolvePreAllocatedRunHeaderAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken)
    {
        RunRecord? existingRun = await _runRepository.GetByIdAsync(scope, runId, cancellationToken);

        if (existingRun is not null)
            return existingRun;

        existingRun = await _runRepository.GetByRunIdAdminAsync(runId, cancellationToken);

        if (existingRun is not null)
            return existingRun;

        throw new InvalidOperationException(
            $"Pre-allocated run '{runId:D}' was not found for authority pipeline start.");
    }

    /// <summary>
    ///     Tier C async admit persists a stub without create-time pins; findings analysis requires pins on the header
    ///     before pipeline stages (same ordering as the greenfield ingest path in <see cref="ExecuteCoreAsync" />).
    /// </summary>
    private async Task EnsureAdmittedRunCreateTimePinsIfMissingAsync(
        RunRecord run,
        ContextIngestionRequest request,
        ScopeContext scope,
        IArchLucidUnitOfWork uow,
        CancellationToken cancellationToken)
    {
        if (run.PinnedPolicyPackIdsHashSha256 is { Length: > 0 })
            return;

        await _runCreatePinOrchestrator
            .ApplyCreateTimePinsAsync(
                run,
                scope,
                ContextIngestionCreateTimePinRequestFactory.FromIngest(request, run.RunId),
                cancellationToken)
            .ConfigureAwait(false);

        await UpdateRunWithTransientRetryAsync(run, uow, cancellationToken);
    }

    /// <summary>
    ///     Persists OTEL trace id, engine provenance and career posture before pipeline stages write
    ///     <see cref="RunRecord.GoldenManifestId" /> (TB-310 committed-header seal).
    /// </summary>
    private async Task PersistRunHeaderEvidenceAnchorsBeforePipelineStagesAsync(
        RunRecord run,
        ContextIngestionRequest request,
        IArchLucidUnitOfWork uow,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(run.OtelTraceId))
            run.OtelTraceId = Activity.Current?.TraceId.ToString();

        RunEngineProvenanceApplicator.TryApplyFromEffectiveAliasId(
            run,
            request.EffectiveModelAliasId,
            _agentModelAliasRegistry);

        // Inline create runs the pipeline to a seal without the explicit Execute tail hook.
        await careerPostureCaptureService.TryCaptureOnHeaderAsync(run, cancellationToken).ConfigureAwait(false);
        await UpdateRunWithTransientRetryAsync(run, uow, cancellationToken);
    }

    private async Task CommitUnitOfWorkWithTransientRetryAsync(IArchLucidUnitOfWork uow, CancellationToken ct) =>
        await OrchestratorTransientDbRetry.ExecuteAsync(uow.CommitAsync, ct);

    private async Task EnqueueDeferredWorkWithTransientRetryAsync(
        Guid runId,
        ScopeContext scope,
        string payloadJson,
        IArchLucidUnitOfWork uow,
        CancellationToken ct) =>
        await OrchestratorTransientDbRetry.ExecuteAsync(
            async token =>
            {
                if (uow.SupportsExternalTransaction)
                {
                    await authorityPipelineWorkRepository.EnqueueAsync(
                        runId,
                        scope.TenantId,
                        scope.WorkspaceId,
                        scope.ProjectId,
                        payloadJson,
                        uow.Connection,
                        uow.Transaction,
                        token);
                }
                else
                {
                    await authorityPipelineWorkRepository.EnqueueAsync(
                        runId,
                        scope.TenantId,
                        scope.WorkspaceId,
                        scope.ProjectId,
                        payloadJson,
                        token);
                }
            },
            ct);

    private RunRecord BuildNewRunRecord(Guid runId, ContextIngestionRequest request, ScopeContext scope)
    {
        RunRecord run = new()
        {
            RunId = runId,
            ArchitectureRequestId = request.ArchitectureRequestId,
            ProjectId = request.ProjectId,
            Description = request.Description,
            CreatedUtc = _analysisClock.UtcNowDateTime(),
            StructuralExecutionMode = StructuralExecutionMode.Simulator
        };
        ApplyScope(run, scope);

        return run;
    }

    private static void ApplyScope(RunRecord run, ScopeContext scope)
    {
        run.TenantId = scope.TenantId;
        run.WorkspaceId = scope.WorkspaceId;
        run.ScopeProjectId = scope.ProjectId;
    }

    private void LogAgentExecutionStateTransition(Guid runId, string currentState, string nextState, string taskIds)
    {
        logger.LogInformationAgentExecutionStateTransition(runId, currentState, nextState, taskIds);
        ArchLucidInstrumentation.RecordOrchestratorStateTransition(runId, currentState, nextState);
    }
}
