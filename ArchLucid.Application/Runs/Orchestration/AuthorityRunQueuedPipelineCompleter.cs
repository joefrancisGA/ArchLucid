using System.Diagnostics;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;

using Serilog.Context;

namespace ArchLucid.Application.Runs.Orchestration;

/// <summary>Queued authority pipeline resume path for <see cref="AuthorityRunOrchestrator" />.</summary>
public sealed partial class AuthorityRunOrchestrator
{
    /// <remarks>
    ///     Resumes a run that was previously persisted with queue semantics: validates the row is still missing a context
    ///     snapshot (idempotent skip), applies the same pipeline timeout linkage as
    ///     <see cref="ExecuteAsync" />, emits a resumed audit envelope, then executes staged work and finalization.
    /// </remarks>
    public Task<RunRecord> CompleteQueuedAuthorityPipelineAsync(
        ContextIngestionRequest request,
        CancellationToken cancellationToken = default) =>
        CompleteQueuedAuthorityPipelineCoreAsync(request, resumeApprovedPreSealReview: false, cancellationToken);

    /// <inheritdoc />
    public Task<RunRecord> ResumeApprovedPreSealReviewAsync(
        ContextIngestionRequest request,
        CancellationToken cancellationToken = default) =>
        CompleteQueuedAuthorityPipelineCoreAsync(request, resumeApprovedPreSealReview: true, cancellationToken);

    private async Task<RunRecord> CompleteQueuedAuthorityPipelineCoreAsync(
        ContextIngestionRequest request, bool resumeApprovedPreSealReview, CancellationToken cancellationToken)
    {
        await using IArchLucidUnitOfWork uow = await unitOfWorkFactory.CreateAsync(cancellationToken);

        Guid? pipelineRunIdForDiagnostics = request.RunId;

        AuthorityPipelineContext? executedContext = null;

        try
        {
            ScopeContext scope = scopeContextProvider.GetCurrentScope();
            bool recover = durableRecovery is not null && uow.SupportsExternalTransaction &&
                           executionOptions?.CurrentValue.EnableDurableAuthorityRecovery == true;
            if (resumeApprovedPreSealReview && !recover)
                throw new ConflictException("Authority pre-seal review is not configured.");

            RunRecord existing = recover
                ? await AuthorityPipelineWorkHandlerCore.FindBoundActiveRunAsync(
                    _runRepository, scope, request.RunId, cancellationToken)
                    ?? throw new ConflictException("Queued Authority run not found in the authorized project.")
                : await ResolvePreAllocatedRunHeaderAsync(scope, request.RunId, cancellationToken);

            if (recover && await durableRecovery!.IsPublishedAsync(scope, existing, cancellationToken))
                return existing;

            if (recover && existing.GoldenManifestId is not null && existing.ArtifactBundleId is not null && existing.CompletedUtc is not null)
                return existing; // Completed legacy run. Do not backfill recovery claims from its header.

            if (!recover && _runStateTransitionService.ShouldSkipQueuedAuthorityPipelineCompletion(existing.ContextSnapshotId))
            {
                if (logger.IsEnabled(LogLevel.Information))

                    logger.LogInformation(
                        "Queued authority completion skipped (already has context): RunId={RunId}",
                        request.RunId);


                LogAgentExecutionStateTransition(request.RunId, "queued_resume", "skipped_idempotent_context_exists",
                    "(none)");

                return existing;
            }

            TimeSpan pipelineTimeout = authorityPipelineOptions.CurrentValue.PipelineTimeout;
            // Redelivery uses the existing run admission stamp, never a fresh full budget.

            if (pipelineTimeout > TimeSpan.Zero && existing.CreatedUtc != default)
            {
                TimeSpan queueAge = _analysisClock.UtcNowDateTime() - existing.CreatedUtc;

                if (queueAge >= pipelineTimeout)
                    throw new AnalysisStageExecutionException("authority.queue", AnalysisStageOutcome.NotStarted);

                if (queueAge > TimeSpan.Zero)
                    pipelineTimeout -= queueAge;
            }

            // The durable outbox can be visible before the post-create model and version pin.
            // Let the outbox retry without taking a recovery-stage attempt on that incomplete header.
            if (recover && existing.ContextSnapshotId is null &&
                !string.IsNullOrWhiteSpace(request.ArchitectureRequestId) &&
                (existing.ArchitectureId is null || existing.ArchitectureId == Guid.Empty ||
                 existing.ArchitectureVersionId is null || existing.ArchitectureVersionId == Guid.Empty ||
                 existing.PinnedArchitectureVersionContentHashSha256 is not { Length: 32 } ||
                 string.IsNullOrWhiteSpace(existing.KnowledgeModelId) ||
                 existing.PinnedKnowledgeModelContentHashSha256 is not { Length: 32 }))
            {
                throw new AdmissionEvidencePinsPendingException();
            }

            using AnalysisExecutionBudget budget = BeginAnalysisBudget(pipelineTimeout, cancellationToken);
            CancellationToken pipelineCt = budget.Token;

            RunRecord run = existing;

            if (!recover)
                await EnsureAdmittedRunCreateTimePinsIfMissingAsync(run, request, scope, uow, pipelineCt);

            LogAgentExecutionStateTransition(run.RunId, "queued_resume", "inline_authority_pipeline_stages", "(none)");

            await using IAsyncDisposable executionConcurrencyLease =
                await _tenantAuthorityPipelineConcurrencyGate.AcquireExecutionSlotAsync(
                    run.TenantId,
                    run.RunId,
                    failFastWhenUnavailable: false,
                    pipelineCt);

            using Activity? runActivity = ArchLucidInstrumentation.AuthorityRun.StartActivity(
                ArchLucidInstrumentation.AuthorityRunRootActivityName);
            runActivity?.SetTag("archlucid.run_id", run.RunId.ToString("D"));

            string logicalCorrelation =
                ActivityCorrelation.FindTagValueInChain(runActivity?.Parent,
                    ActivityCorrelation.LogicalCorrelationIdTag)
                ?? run.RunId.ToString("D");
            runActivity?.SetTag(ActivityCorrelation.LogicalCorrelationIdTag, logicalCorrelation);

            using IDisposable serilogCorrelation = LogContext.PushProperty("CorrelationId", logicalCorrelation);

            if (string.IsNullOrWhiteSpace(run.OtelTraceId))
                run.OtelTraceId = Activity.Current?.TraceId.ToString();

            AuthorityPipelineContext ctx = new()
            {
                Run = run,
                Request = request,
                UnitOfWork = uow,
                Scope = scope,
                RunActivity = runActivity,
                ExecutionBudget = budget,
                UsesDurableRecovery = recover
            };

            await auditService.LogAsync(
                new AuditEvent
                {
                    EventType = AuditEventTypes.RunStarted,
                    RunId = run.RunId,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId,
                    DataJson = JsonSerializer.Serialize(
                        new
                        {
                            run.ProjectId,
                            Queued = true,
                            ResumedFromQueue = true
                        },
                        AuditJsonSerializationOptions.Instance)
                },
                pipelineCt);

            if (recover)
            {
                await uow.CommitAsync(pipelineCt);

                return await durableRecovery!.ExecuteAsync(ctx, async (stageUow, token) =>
                {
                    await EnsureAdmittedRunCreateTimePinsIfMissingAsync(run, request, scope, stageUow, token);
                    await PersistRunHeaderEvidenceAnchorsBeforePipelineStagesAsync(run, request, stageUow, token);
                }, (stageUow, token) => _authorityCommittedPipelineFinalizer.FinalizeAsync(run, ctx.ContextSnapshot!,
                    ctx.FindingsSnapshot!, ctx.Manifest!, ctx.Trace!, scope, stageUow, token),
                    cancellationToken, resumeApprovedPreSealReview);
            }

            if (_authorityPipelineStagesExecutionDriver.RequiresCommittedRunHeaderBeforeStages)
                await CommitUnitOfWorkWithTransientRetryAsync(uow, pipelineCt);

            await PersistRunHeaderEvidenceAnchorsBeforePipelineStagesAsync(run, request, uow, pipelineCt);

            executedContext = ctx;
            AuthorityPipelineStagesExecutionResult stageResult =
                await _authorityPipelineStagesExecutionDriver.ExecuteStagesAsync(ctx, pipelineCt);

            if (stageResult.NeedsFinalizeOnCurrentUnitOfWork)
            {
                LogAgentExecutionStateTransition(run.RunId, "inline_authority_pipeline_stages", "authority_pipeline_finalize",
                    "(none)");

                budget.EnsureCanContinue("authority.finalize");
                RunRecord finalized = await _authorityCommittedPipelineFinalizer.FinalizeAsync(
                    run,
                    ctx.ContextSnapshot!,
                    ctx.FindingsSnapshot!,
                    ctx.Manifest!,
                    ctx.Trace!,
                    scope,
                    uow,
                    pipelineCt);

                LogAgentExecutionStateTransition(run.RunId, "authority_pipeline_finalize", "authority_pipeline_committed",
                    "(none)");

                return finalized;
            }

            if (stageResult.CompletedRun is null)
                throw new InvalidOperationException("Authority pipeline stages completed without a run record.");

            LogAgentExecutionStateTransition(run.RunId, "inline_authority_pipeline_stages",
                "authority_pipeline_finished_out_of_band", "(none)");

            return stageResult.CompletedRun;
        }
        catch (ConflictException ex) when (ex.Code == PreSealFindingConflictReviewService.AwaitingReviewCode)
        {
            await uow.RollbackAsync(CancellationToken.None);
            throw;
        }
        catch (AdmissionEvidencePinsPendingException)
        {
            await uow.RollbackAsync(CancellationToken.None);
            throw;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested &&
                                   (ex is OperationCanceledException ||
                                    ex is AnalysisStageExecutionException { Outcome: AnalysisStageOutcome.TimedOut or AnalysisStageOutcome.NotStarted }))
        {
            await uow.RollbackAsync(CancellationToken.None);

            await RecordTerminatedStageOutcomesAsync(executedContext);

            logger.LogError(
                "Queued authority pipeline timed out after {PipelineTimeout}. RunId={RunId}",
                authorityPipelineOptions.CurrentValue.PipelineTimeout,
                pipelineRunIdForDiagnostics);

            ArchLucidInstrumentation.PipelineTimeoutsTotal.Add(1);

            throw;
        }
        catch (Exception ex)
        {
            await uow.RollbackAsync(CancellationToken.None);

            await RecordTerminatedStageOutcomesAsync(executedContext);

            logger.LogError(
                ex,
                "Queued authority pipeline failed; transaction rolled back. RunId={RunId}",
                pipelineRunIdForDiagnostics);

            throw;
        }
    }

    internal const string AdmissionEvidencePinsPendingCode = "authority_admission_pins_pending";

    internal sealed class AdmissionEvidencePinsPendingException()
        : InvalidOperationException("Deferred Authority run is waiting for its admission evidence pins.");
}
