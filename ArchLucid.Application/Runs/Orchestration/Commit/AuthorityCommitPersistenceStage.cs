using System.Text.Json;

using ArchLucid.Application.Authority;
using ArchLucid.Application.Common;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Application.Runs.Sample;
using ArchLucid.Application.Runs.Telemetry;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Contracts.Persistence.Artifacts;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Core.UserPreferences;
using ArchLucid.Decisioning.DecisionTraces;
using ArchLucid.Decisioning.Decisions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Cm = ArchLucid.Contracts.Manifest;
using DomainRuleAuditTracePayload = ArchLucid.Decisioning.DecisionTraces.RuleAuditTracePayload;

namespace ArchLucid.Application.Runs.Orchestration.Commit;

/// <inheritdoc cref="IAuthorityCommitPersistenceStage" />
public sealed class AuthorityCommitPersistenceStage(
    IManifestFinalizationService manifestFinalizationService,
    IAuthorityCommitIdempotencyHandler idempotencyHandler,
    IBaselineMutationAuditService baselineMutationAudit,
    IScopeContextProvider scopeContextProvider,
    ITrialFunnelCommitHook trialFunnelCommitHook,
    IFirstSessionLifecycleHook firstSessionLifecycleHook,
    PostCommitProjectionEnqueuer postCommitProjectionEnqueuer,
    IRunRepository runRepository,
    IAgentTaskRepository taskRepository,
    IAuditService auditService,
    IRunTelemetryRepository runTelemetryRepository,
    IAuthorityCommitFailureRecorder failureRecorder,
    IArtifactBundleRepository artifactBundleRepository,
    IOptions<GenerateIacStubsOptions> generateIacStubsOptions,
    IOptions<RerankFindingsOptions> rerankFindingsOptions,
    IUserWorkspaceModeReader userWorkspaceModeReader,
    ILogger<AuthorityCommitPersistenceStage> logger) : IAuthorityCommitPersistenceStage
{
    private readonly IManifestFinalizationService _manifestFinalizationService =
        manifestFinalizationService ?? throw new ArgumentNullException(nameof(manifestFinalizationService));

    private readonly IAuthorityCommitIdempotencyHandler _idempotencyHandler =
        idempotencyHandler ?? throw new ArgumentNullException(nameof(idempotencyHandler));

    private readonly IBaselineMutationAuditService _baselineMutationAudit =
        baselineMutationAudit ?? throw new ArgumentNullException(nameof(baselineMutationAudit));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly ITrialFunnelCommitHook _trialFunnelCommitHook =
        trialFunnelCommitHook ?? throw new ArgumentNullException(nameof(trialFunnelCommitHook));

    private readonly IFirstSessionLifecycleHook _firstSessionLifecycleHook =
        firstSessionLifecycleHook ?? throw new ArgumentNullException(nameof(firstSessionLifecycleHook));

    private readonly PostCommitProjectionEnqueuer _postCommitProjectionEnqueuer =
        postCommitProjectionEnqueuer ?? throw new ArgumentNullException(nameof(postCommitProjectionEnqueuer));

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IAgentTaskRepository _taskRepository =
        taskRepository ?? throw new ArgumentNullException(nameof(taskRepository));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IRunTelemetryRepository _runTelemetryRepository =
        runTelemetryRepository ?? throw new ArgumentNullException(nameof(runTelemetryRepository));

    private readonly IAuthorityCommitFailureRecorder _failureRecorder =
        failureRecorder ?? throw new ArgumentNullException(nameof(failureRecorder));

    private readonly IArtifactBundleRepository _artifactBundleRepository =
        artifactBundleRepository ?? throw new ArgumentNullException(nameof(artifactBundleRepository));

    private readonly IOptions<GenerateIacStubsOptions> _generateIacStubsOptions =
        generateIacStubsOptions ?? throw new ArgumentNullException(nameof(generateIacStubsOptions));

    private readonly IOptions<RerankFindingsOptions> _rerankFindingsOptions =
        rerankFindingsOptions ?? throw new ArgumentNullException(nameof(rerankFindingsOptions));

    private readonly IUserWorkspaceModeReader _userWorkspaceModeReader =
        userWorkspaceModeReader ?? throw new ArgumentNullException(nameof(userWorkspaceModeReader));

    private readonly ILogger<AuthorityCommitPersistenceStage> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<CommitRunResult> FinalizeAndCompleteAsync(
        ArchitectureRun run,
        string runId,
        Guid runGuid,
        RunRecord runRecord,
        ArchitectureRequest request,
        string actorDisplayName,
        string actorId,
        ReadyForCommitRun readyForCommitRun,
        AuthorityCommitDecisionMaterializationResult materialization,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorDisplayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ManifestFinalizationResult finalization;
        try
        {
            ScopeContext scope = _scopeContextProvider.GetCurrentScope();
            ArtifactBundle? preloadedArtifactBundle = null;

            if (runRecord.ArtifactBundleId is Guid)
            {
                // Pipeline artifacts are stored against the execution manifest, which
                // can differ from the new manifest materialized during commit.
                Guid pipelineManifestId = runRecord.GoldenManifestId
                    ?? throw new ConflictException(
                        $"Run '{runId}' has an artifact bundle but no pipeline manifest anchor.");

                preloadedArtifactBundle = await _artifactBundleRepository.GetByManifestIdAsync(
                    scope,
                    pipelineManifestId,
                    loadArtifactBodies: true,
                    cancellationToken);
            }

            finalization = await _manifestFinalizationService.FinalizeAsync(
                new ManifestFinalizationRequest
                {
                    RunId = runGuid,
                    ExpectedFindingsSnapshotId = runRecord.FindingsSnapshotId!.Value,
                    ExpectedArtifactBundleId = runRecord.ArtifactBundleId,
                    ActorUserId = actorId,
                    ActorUserName = actorDisplayName,
                    CorrelationId = null,
                    ManifestModel = materialization.ManifestModel,
                    Contract = materialization.Contract,
                    Keying = BuildSaveContractsManifestOptions(materialization.ManifestModel, materialization.Trace),
                    Trace = materialization.Trace,
                    PreloadedFindingsSnapshot = materialization.FindingsForFinalization,
                    PreloadedScopePolicyPackAssignments = materialization.ScopePolicyPackAssignments,
                    PinnedFocusedPilotModeEnabled = runRecord.PinnedFocusedPilotModeEnabled,
                    PinnedFocusedPilotCloudProvider = runRecord.PinnedFocusedPilotCloudProvider,
                    PreloadedArchitectureRequest = request,
                    PreloadedArtifactBundle = preloadedArtifactBundle,
                    SkipPersistingPipelineArtifacts = materialization.SkipPersistingPipelineArtifacts,
                    ReadyForCommitHandle = readyForCommitRun
                },
                cancellationToken);

            if (finalization.WasIdempotentReturn)
            {
                CommitRunResult? idempotentReplay = await _idempotencyHandler.TryReturnCommittedAsync(run, runId, cancellationToken);

                if (idempotentReplay is not null)
                    return idempotentReplay ??
                           throw new ConflictException($"Run '{runId}' was finalized idempotently but the committed manifest could not be reloaded.");

                ArchitectureRun? runReloaded = await ArchitectureRunAuthorityReader.TryGetArchitectureRunAsync(
                    _runRepository,
                    _scopeContextProvider,
                    _taskRepository,
                    runId,
                    cancellationToken);

                if (runReloaded is not null)
                    idempotentReplay = await _idempotencyHandler.TryReturnCommittedAsync(runReloaded, runId, cancellationToken);

                return idempotentReplay ??
                       throw new ConflictException($"Run '{runId}' was finalized idempotently but the committed manifest could not be reloaded.");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await _failureRecorder.RecordFailureAsync(actorDisplayName, runId, $"Persist failed: {ex.GetType().Name}", cancellationToken);
            throw;
        }

        ManifestDocument persisted =
            finalization.PersistedManifest ?? throw new InvalidOperationException("Manifest finalization returned no persisted model.");
        Cm.GoldenManifest contract = materialization.Contract;
        DecisionTrace trace = materialization.Trace;

        // Working mode is keyed by canonical actor id (jwt oid), not display name — same as
        // FinalizeReadinessService / career artifact gates (ADR 0075).
        if (await _userWorkspaceModeReader.IsWorkingDeskAsync(actorId, cancellationToken))
        {
            await AuthorityCommittedChainDurableAudit.LogRequiredAsync(
                _auditService,
                _scopeContextProvider,
                actorId,
                actorDisplayName,
                _logger,
                runGuid,
                contract.SystemName,
                AuthorityCommittedChainDurableAudit.FromManifestDocument(persisted),
                "authority-career-commit",
                richFindingsAndGraph: true,
                cancellationToken);
        }

        if (!finalization.CommitCompletedEchoCoCommitted)
        {
            await _baselineMutationAudit.RecordAsync(
                AuditEventTypes.Baseline.Architecture.RunCompleted,
                actorDisplayName,
                runId,
                $"ManifestVersion={contract.Metadata.ManifestVersion}; SystemName={contract.SystemName}; WarningCount={persisted.Warnings.Count}; CommitPath=authority",
                cancellationToken);
        }
        ScopeContext commitScope = _scopeContextProvider.GetCurrentScope();
        DateTimeOffset committedUtc = TimeProvider.System.GetUtcNow();
        await _trialFunnelCommitHook.OnTrialTenantManifestCommittedAsync(commitScope.TenantId, committedUtc, cancellationToken);
        await _firstSessionLifecycleHook.OnSuccessfulManifestCommitAsync(commitScope.TenantId, cancellationToken);
        WizardPilotCommitTelemetry.RecordIfWizardSourced(request, runRecord, committedUtc.UtcDateTime);

        await _postCommitProjectionEnqueuer.EnqueueAfterCommitAsync(
            runGuid,
            commitScope,
            enqueueSampleRunPurge: !runRecord.IsSample,
            enqueueFindingPriorityRerank: _rerankFindingsOptions.Value.Enabled,
            enqueueIacStubGeneration: _generateIacStubsOptions.Value.Enabled,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(run.RequestId))
        {
            int remainingActiveRuns = await _runRepository.CountActiveRunsForArchitectureRequestAsync(
                commitScope,
                run.RequestId,
                cancellationToken);

            if (remainingActiveRuns == 0)
            {
                AuditEvent requestReleased = commitScope.CreateAuditEvent(
                    AuditEventTypes.RequestReleased,
                    actorId,
                    actorDisplayName,
                    JsonSerializer.Serialize(
                        new
                        {
                            architectureRequestId = run.RequestId,
                            remainingActiveRunsAfterCommit = remainingActiveRuns,
                            trigger = "commit"
                        },
                        AuditJsonSerializationOptions.Instance));
                requestReleased.RunId = runGuid;

                await _auditService.LogAsync(requestReleased, cancellationToken);
            }
        }

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation(
                "Architecture run committed (authority): RunId={RunId} ManifestVersion={Version} WarningCount={Wc}",
                LogSanitizer.Sanitize(runId),
                contract.Metadata.ManifestVersion,
                persisted.Warnings.Count);

        try
        {
            DateTime telemetryCommitUtc = TimeProvider.System.UtcNowDateTime();
            CommitRunTelemetryMetrics telemetry = CommitRunTelemetryMetrics.FromCommitContext(
                runRecord,
                materialization.EvidencePackageForTelemetry,
                materialization.AgentResultsForTelemetry,
                telemetryCommitUtc,
                persisted);
            await TryInsertRunTelemetryAsync(runGuid, telemetry, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarningWithSanitizedUserArg(ex, "Failed to insert RunTelemetry for RunId={RunId}", runId);
        }

        await _failureRecorder.TryPublishAzureDevOpsCommitStatusBestEffortAsync(runId, succeeded: true, cancellationToken);

        return new CommitRunResult
        {
            Manifest = contract,
            DecisionTraces = [DecisionTraceRecordMapper.ToDto(trace)],
            Warnings = persisted.Warnings.Count == 0 ? [] : [.. persisted.Warnings],
            CommittedArtifactInventory = persisted.CommittedArtifactInventory,
        };
    }

    private static SaveContractsManifestOptions BuildSaveContractsManifestOptions(ManifestDocument manifestModel, DecisionTrace trace)
    {
        DomainRuleAuditTracePayload audit = trace.RequireRuleAudit();
        return new SaveContractsManifestOptions
        {
            ManifestId = manifestModel.ManifestId,
            RunId = manifestModel.RunId,
            ContextSnapshotId = manifestModel.ContextSnapshotId,
            GraphSnapshotId = manifestModel.GraphSnapshotId,
            FindingsSnapshotId = manifestModel.FindingsSnapshotId,
            DecisionTraceId = audit.DecisionTraceId,
            RuleSetId = manifestModel.RuleSetId,
            RuleSetVersion = manifestModel.RuleSetVersion,
            RuleSetHash = manifestModel.RuleSetHash,
            CreatedUtc = manifestModel.CreatedUtc,
            PrecomputedManifestHash = manifestModel.ManifestHash
        };
    }

    private async Task TryInsertRunTelemetryAsync(Guid runGuid, CommitRunTelemetryMetrics telemetry, CancellationToken cancellationToken)
    {
        RunCommitTelemetryWriteRequest request = new(
            runGuid,
            telemetry.RequestDurationMs,
            telemetry.AgentExecutionDurationMs,
            telemetry.ManualReviewDurationMs,
            telemetry.EstimatedHoursSaved);

        await _runTelemetryRepository.InsertCommitMetricsIfAbsentAsync(request, cancellationToken);
    }
}
