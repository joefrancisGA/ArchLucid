using ArchLucid.Application.Analysis;
using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Application.Governance;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Resilience;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence;

public interface IAzureInventorySnapshotPostMaterializeCoordinator
{
    Task OnSnapshotMaterializedAsync(
        ScopeContext scope,
        Guid snapshotId,
        string? subscriptionId,
        CancellationToken cancellationToken = default);
}

public sealed class AzureInventorySnapshotPostMaterializeCoordinator(
    IAzureInventorySnapshotRepository snapshotRepository,
    IAzureInventoryDiffService diffService,
    IOptions<SecureNowArchitectNeighborhoodOptions> neighborhoodOptions,
    ISecureNowArchitectNeighborhoodRunner neighborhoodRunner,
    IPrivilegePathEngine privilegePathEngine,
    IIntendedReachabilityEngine intendedReachabilityEngine,
    IToxicCombinationEngine toxicCombinationEngine,
    ICapabilityToFlowEngine capabilityToFlowEngine,
    ISharedControlBlastRadiusEngine sharedControlBlastRadiusEngine,
    IFourRealityDriftEngine fourRealityDriftEngine,
    IPathRankingEngine pathRankingEngine,
    ICutPointAnalysisEngine cutPointAnalysisEngine,
    ISecurityEvidencePathRoutingSyncService pathRoutingSyncService,
    IOptionsMonitor<AnalysisStageExecutionOptions>? executionOptions = null,
    TimeProvider? timeProvider = null,
    SecureNowAnalysisDurableRecovery? durableRecovery = null,
    SecureNowDependencyInputs? dependencyInputs = null,
    IInventoryChangeJournal? inventoryChangeJournal = null,
    ILogger<AzureInventorySnapshotPostMaterializeCoordinator>? logger = null,
    HistoricalImpactCapture? historicalImpact = null,
    SecureNowPostureCapture? postureCapture = null,
    SecureNowRelationshipRemovalShadow? relationshipRemovalShadow = null,
    IConditionalRiskAcceptanceRevalidationListener? conditionalRiskAcceptanceRevalidation = null) : IAzureInventorySnapshotPostMaterializeCoordinator
{
    public async Task OnSnapshotMaterializedAsync(
        ScopeContext scope,
        Guid snapshotId,
        string? subscriptionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        AnalysisStageExecutionOptions options = executionOptions?.CurrentValue ?? new AnalysisStageExecutionOptions();

        if (durableRecovery is not null && options.EnableDurableSecureNowRecovery)
        {
            SecureNowAnalysisRecoveryJob job = await durableRecovery.AdmitAsync(
                scope, snapshotId, subscriptionId, neighborhoodOptions.Value.FullRecompute, cancellationToken);
            await ResumeJobAsync(job, cancellationToken);

            return;
        }

        using AnalysisExecutionBudget budget = new(options, timeProvider ?? TimeProvider.System,
            options.GetSecureNowRunTimeout(), cancellationToken);
        await ExecuteAsync(scope, snapshotId, subscriptionId, neighborhoodOptions.Value.FullRecompute, budget, cancellationToken);
    }

    public async Task ResumeJobAsync(SecureNowAnalysisRecoveryJob job, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        ScopeContext scope = job.CreateScope();

        if (durableRecovery is null)
            throw new InvalidOperationException("SecureNow recovery requires SQL storage.");

        await durableRecovery.ExecuteAsync(job, async (budget, token) =>
        {
            AzureInventorySnapshotRecord? snapshot = await snapshotRepository.TryGetBySnapshotIdAsync(scope, job.SnapshotId, token);

            if (snapshot is null || snapshot.SnapshotId != job.SnapshotId || snapshot.TenantId != job.TenantId
                || snapshot.WorkspaceId != job.WorkspaceId || snapshot.ProjectId != job.ProjectId
                || !string.Equals(snapshot.SubscriptionId, job.SubscriptionId, StringComparison.Ordinal))
                throw new AnalysisStageExecutionException("securenow.snapshot_binding", AnalysisStageOutcome.Failed);

            SecureNowDependencyVersions? version = null;

            if (budget.RecoverySession is { Versioned: true } session)
            {
                if (dependencyInputs is null)
                    throw new AnalysisDependencyRejectionException("securenow.job", "dependency_provider_unavailable");

                version = await dependencyInputs.ConfigurationAsync(ProjectScopeKey.From(scope), job.SnapshotId, token);
                session.BindSnapshot(SnapshotBinding(snapshot), version);

                if (session.UsesGraph)
                    session.BindOutputWitness((stage, ct) => dependencyInputs.ReadGraphOutputWitnessAsync(scope, job.SnapshotId, stage, ct));
            }

            await ExecuteAsync(scope, job.SnapshotId, job.SubscriptionId, job.FullRecompute, budget, token,
                snapshot, version);
        }, cancellationToken);

        if (historicalImpact is not null)
            await historicalImpact.CapturePublishedAsync(HistoricalImpactProjection.Product.SecureNow, job.SnapshotId, cancellationToken);

        if (postureCapture is not null)
            await postureCapture.CapturePublishedAsync(job.SnapshotId, cancellationToken);
    }

    private async Task ExecuteAsync(
        ScopeContext scope, Guid snapshotId, string? subscriptionId, bool fullRecomputeRequested,
        AnalysisExecutionBudget budget, CancellationToken cancellationToken,
        AzureInventorySnapshotRecord? target = null, SecureNowDependencyVersions? version = null)
    {
        using IDisposable analysisRun = SecureNowAnalysisRun.Begin(budget);

        Guid? priorSnapshotId = null;
        AzureInventoryDiffComputeResult? diffResult = null;

        if (!string.IsNullOrWhiteSpace(subscriptionId))
        {
            priorSnapshotId = await budget.ExecuteAsync("securenow.prior_snapshot",
                token => snapshotRepository.TryGetPriorMaterializedSnapshotIdAsync(scope, subscriptionId, snapshotId, token),
                cancellationToken,
                retrySafeRead: static failure => failure is ReplaySafeAnalysisReadException retry
                    ? new AnalysisReadRetrySignal(retry.RetryAfter)
                    : null);

            if (priorSnapshotId == Guid.Empty)
            {
                priorSnapshotId = null;
            }

            if (priorSnapshotId is not null)
            {
                if (budget.RecoverySession is { Versioned: true } session)
                {
                    AzureInventorySnapshotRecord? source = await snapshotRepository.TryGetBySnapshotIdAsync(
                        scope, priorSnapshotId.Value, cancellationToken);
                    session.BindPrior(priorSnapshotId, source is null ? null : SnapshotBinding(source));
                }

                diffResult = await budget.ExecuteAsync("securenow.diff",
                    token => diffService.ComputeAndPersistDiffAsync(scope, priorSnapshotId.Value, snapshotId, token),
                    cancellationToken, succeeded: static result => result.Succeeded && result.ConsumerFanOutSucceeded);
            }
        }

        try
        {
            if (budget.RecoverySession is { Versioned: true } recovery)
            {
                await RunVersionedAsync(scope, target!, version!, priorSnapshotId, diffResult, budget, recovery, cancellationToken);

                return;
            }

            if (budget.RecoverySession is not null &&
                diffResult is ({ Succeeded: false } or { ConsumerFanOutSucceeded: false }))
                throw new AnalysisStageExecutionException("securenow.diff", AnalysisStageOutcome.Failed);

            bool fullRecompute = fullRecomputeRequested
                || priorSnapshotId is null
                || diffResult is { Succeeded: false }
                || diffResult is { ConsumerFanOutSucceeded: false };

            if (fullRecompute)
            {
                await RunFullSecureNowPipelineAsync(scope, snapshotId, budget);

                return;
            }

            if (diffResult is { Succeeded: true, Changes.Count: 0 })
            {
                await budget.ExecuteAsync("securenow.carry_forward", token =>
                    neighborhoodRunner.CarryForwardAllAsync(scope, priorSnapshotId!.Value, snapshotId, token), cancellationToken);
            }

            await RunDownstreamSecureNowPipelineAsync(scope, snapshotId, budget);
        }
        finally
        {
            await NotifyConditionalRiskAcceptanceRevalidationAsync(scope, snapshotId, diffResult, cancellationToken);
        }
    }

    private async Task NotifyConditionalRiskAcceptanceRevalidationAsync(
        ScopeContext scope,
        Guid snapshotId,
        AzureInventoryDiffComputeResult? diffResult,
        CancellationToken cancellationToken)
    {
        if (conditionalRiskAcceptanceRevalidation is null)
            return;

        await conditionalRiskAcceptanceRevalidation.NotifyInventoryMaterializedAsync(
            scope,
            snapshotId,
            diffResult,
            cancellationToken);
    }

    private async Task RunVersionedAsync(ScopeContext scope, AzureInventorySnapshotRecord target, SecureNowDependencyVersions version,
        Guid? prior, AzureInventoryDiffComputeResult? diff, AnalysisExecutionBudget budget,
        SecureNowRecoverySession recovery, CancellationToken ct)
    {
        SecureNowDependencyInputs inputs = dependencyInputs!;
        int maxAgeHours = executionOptions?.CurrentValue.SecureNowReuseMaxAgeHours ?? 24;

        if (!inputs.Eligible(target, maxAgeHours))
            throw new AnalysisDependencyRejectionException("securenow.reuse_plan", "incomplete_or_stale_inventory");

        SecureNowReassessmentJournalWindow.UnchangedBinding? journalBinding = null;
        SecureNowReassessmentJournalWindow.ChangedDeliveryBinding? changedJournalBinding = null;
        SecureNowReassessmentJournalWindow? journalWindow = inventoryChangeJournal is null
            ? null : new(inventoryChangeJournal, timeProvider ?? TimeProvider.System);
        var targetKey = ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(scope), target.SnapshotId);
        var maximumAge = TimeSpan.FromHours(Math.Clamp(maxAgeHours, 1, 720));
        string? reason;
        if (recovery.FullRecompute)
        {
            reason = "full_recompute_requested";
        }
        else if (prior is not { } source
            || diff is not { Succeeded: true, ConsumerFanOutSucceeded: true, DiffId: { } diffId })
        {
            reason = "incremental_equivalence_unproven";
        }
        else if (diff.Changes.Count == 0)
        {
            if (journalWindow is null || !Guid.TryParseExact(target.SubscriptionId, "D", out Guid subscription)
                || (journalBinding = await journalWindow.ConfirmUnchangedAsync(
                    targetKey, source, subscription, diffId, maximumAge, ct)) is null
                || journalBinding.ObservedUtc.UtcDateTime != target.CapturedUtc)
            {
                reason = "journal_unchanged_lineage_unverified";
            }
            else
            {
                reason = await inputs.CarryForwardRejectionAsync(scope, target, source, version.Paths, maxAgeHours, ct);
            }
        }
        else if (journalWindow is null || !Guid.TryParseExact(target.SubscriptionId, "D", out Guid changedSubscription)
            || (changedJournalBinding = await journalWindow.ConfirmChangedDeliveryAsync(
                targetKey, source, changedSubscription, diffId, maximumAge, ct)) is null
            || changedJournalBinding.ObservedUtc.UtcDateTime != target.CapturedUtc)
        {
            reason = "journal_changed_lineage_unverified";
        }
        else if (changedJournalBinding.WholeScopeRequired || !CanReuseChangedNeighborhood(diff!, changedJournalBinding))
        {
            // A local receipt is not enough when the diff summary does not name the same delivery.
            reason = changedJournalBinding.WholeScopeRequired
                ? "journal_whole_scope_required"
                : "changed_inventory_selective_unproven";
        }
        else
        {
            reason = null;
        }

        string plan = reason is not null
            ? "full_recompute"
            : changedJournalBinding is not null ? "neighborhood_recompute" : "carry_forward";
        string binding = AnalysisDependencyFingerprint.Digest(new { Plan = plan, Prior = prior, DiffId = diff?.DiffId, MaxAgeHours = maxAgeHours });
        object? journalPlan = journalBinding ?? (object?)changedJournalBinding;

        if (journalPlan is not null)
            binding = AnalysisDependencyFingerprint.Digest(new { PlanInput = binding, Journal = journalPlan });
        string admitted = await recovery.PinPlanAsync(binding, plan, ct);

        if (admitted != plan)
            throw new AnalysisDependencyRejectionException("securenow.reuse_plan", "stale_snapshot_plan");

        string reportedReason = reason ?? (plan == "neighborhood_recompute"
            ? "changed_inventory_neighborhood"
            : "verified_source");
        logger?.LogInformation("SecureNow dependency decision. SnapshotId={SnapshotId} Plan={Plan} Reason={Reason}",
            target.SnapshotId, plan, reportedReason);

        SecureNowDependencyReceipt? predecessor = null;
        if (plan == "carry_forward")
        {
            var pinned = journalBinding!;
            await budget.ExecuteAsync("securenow.carry_forward", token =>
                neighborhoodRunner.CarryForwardAllAsync(scope, prior!.Value, target.SnapshotId, token), ct);
            await RequireEngineAsync(budget, "securenow.drift",
                token => fourRealityDriftEngine.RunAsync(scope, target.SnapshotId, SecureNowArchitectConstants.SystemActorId, token));
            await RunRankingAndCutPointAnalysisAsync(scope, target.SnapshotId, budget);
            await budget.ExecuteAsync("securenow.routing",
                token => pathRoutingSyncService.SyncSnapshotAsync(scope, target.SnapshotId, token), ct);

            var verified = await inputs.VerifyCarryForwardAsync(scope, target, prior!.Value, version.Paths, maxAgeHours, ct);

            if (verified.Rejection is not null)
                throw new AnalysisDependencyRejectionException("securenow.carry_forward", "source_changed_during_execution");

            if (pinned != await journalWindow!.ConfirmUnchangedAsync(
                targetKey, pinned.Source, pinned.Subscription, pinned.Diff, maximumAge, ct))
                throw new AnalysisDependencyRejectionException("securenow.carry_forward", "journal_changed_during_execution");

            predecessor = verified.Receipt;
        }
        else if (plan == "neighborhood_recompute")
        {
            await RunNeighborhoodOrFullAsync(scope, target, changedJournalBinding!, diff!, journalWindow!, targetKey,
                maximumAge, budget, ct);
        }
        else
        {
            await RunFullSecureNowPipelineAsync(scope, target.SnapshotId, budget);
        }

        SecureNowDependencyReceipt? receipt = await inputs.CreateReceiptAsync(
            scope, target, version.Paths, maxAgeHours, recovery.CompleteForCarryForward, ct);
        if (receipt is not null && plan == "full_recompute" && !recovery.ReusedPathStage
            && prior is { } previousSnapshot && diff is { } observedDiff
            && relationshipRemovalShadow is not null && relationshipRemovalShadow.IsSelected(target.SnapshotId)
            && budget.CanSpendAdvisoryTime(SecureNowRelationshipRemovalShadow.RequiredRemaining))
        {
            await relationshipRemovalShadow.ObserveAsync(scope, target, previousSnapshot, observedDiff, receipt,
                maxAgeHours, budget.Token);
        }

        AzureInventorySnapshotRecord? current = await snapshotRepository.TryGetBySnapshotIdAsync(scope, target.SnapshotId, ct);

        if (current is null || SnapshotBinding(target) != SnapshotBinding(current) ||
            version != await inputs.ConfigurationAsync(ProjectScopeKey.From(scope), target.SnapshotId, ct))
            throw new AnalysisDependencyRejectionException("securenow.job", "inputs_changed_during_execution");

        if (receipt is null)
            throw new AnalysisDependencyRejectionException("securenow.job", "incomplete_path_coverage");

        recovery.Receipt = receipt with
        {
            SettingsSha256 = version.PathsSettingsSha256,
            AlgorithmSetVersion = (plan is "full_recompute" or "neighborhood_recompute") && !recovery.ReusedPathStage
                ? PathAlgorithmSetVersion() : predecessor?.AlgorithmSetVersion,
            PriorSnapshotId = plan == "neighborhood_recompute" ? prior : predecessor?.SnapshotId,
            PriorPathReceiptSha256 = predecessor is { } inherited ? AnalysisDependencyFingerprint.Digest(inherited) : null,
            ResourceAnalysisCoverageIncomplete = recovery.ResourceAnalysisCoverageIncomplete ?? true,
            ResourceAnalysisCoverageModuleBuildId = FourRealityDriftResourceCoverage.ModuleBuildId,
            ResourceAnalysisCoverageDigest = recovery.ResourceAnalysisCoverageDigest,
        };
    }

    /// <summary>
    /// A bounded journal delivery can reuse the neighborhood runner. Anything wider stays a full recompute.
    /// </summary>
    private static bool CanReuseChangedNeighborhood(
        AzureInventoryDiffComputeResult diff,
        SecureNowReassessmentJournalWindow.ChangedDeliveryBinding journal)
    {
        if (diff.Summary is null || diff.Changes.Count == 0 || diff.Changes.Count != journal.Changes.Count)
            return false;

        if (diff.Summary.DiffId != journal.Diff || diff.Summary.SnapshotAId != journal.Source
            || diff.Summary.SnapshotBId != journal.Target)
            return false;

        return true;
    }

    private async Task RunNeighborhoodOrFullAsync(
        ScopeContext scope,
        AzureInventorySnapshotRecord target,
        SecureNowReassessmentJournalWindow.ChangedDeliveryBinding pinned,
        AzureInventoryDiffComputeResult diff,
        SecureNowReassessmentJournalWindow journalWindow,
        ProjectSnapshotScopeKey targetKey,
        TimeSpan maximumAge,
        AnalysisExecutionBudget budget,
        CancellationToken ct)
    {
        SecureNowArchitectNeighborhoodRecomputeResult neighborhood =
            await neighborhoodRunner.RecomputeNeighborhoodAsync(scope, diff.Summary!, diff.Changes, ct);

        if (!neighborhood.Succeeded)
        {
            logger?.LogInformation(
                "SecureNow neighborhood recompute was not accepted. SnapshotId={SnapshotId} Error={Error}",
                target.SnapshotId,
                neighborhood.ErrorMessage);
            await RunFullSecureNowPipelineAsync(scope, target.SnapshotId, budget);

            return;
        }

        SecureNowReassessmentJournalWindow.ChangedDeliveryBinding? again = await journalWindow.ConfirmChangedDeliveryAsync(
            targetKey, pinned.Source, pinned.Subscription, pinned.Diff, maximumAge, ct);

        if (again is null || again.Diff != pinned.Diff || again.Source != pinned.Source
            || again.ObservedUtc != pinned.ObservedUtc || again.WholeScopeRequired
            || again.Changes.Count != pinned.Changes.Count)
            throw new AnalysisDependencyRejectionException("securenow.neighborhood", "journal_changed_during_execution");

        await RunStagesOutsideNeighborhoodAsync(scope, target.SnapshotId, budget);
    }

    /// <summary>
    /// Path engines already ran inside the neighborhood. These stages still read the whole snapshot.
    /// </summary>
    private async Task RunStagesOutsideNeighborhoodAsync(ScopeContext scope, Guid snapshotId, AnalysisExecutionBudget budget)
    {
        const string actor = SecureNowArchitectConstants.SystemActorId;
        await RequireEngineAsync(budget, "securenow.capability_flow",
            token => capabilityToFlowEngine.RunAsync(scope, snapshotId, actor, token));
        await RequireEngineAsync(budget, "securenow.shared_control",
            token => sharedControlBlastRadiusEngine.RunAsync(scope, snapshotId, actor, token));
        await RequireEngineAsync(budget, "securenow.drift",
            token => fourRealityDriftEngine.RunAsync(scope, snapshotId, actor, token));
        await RunRankingAndCutPointAnalysisAsync(scope, snapshotId, budget);
        await budget.ExecuteAsync("securenow.routing",
            token => pathRoutingSyncService.SyncSnapshotAsync(scope, snapshotId, token), budget.Token);
    }

    private string PathAlgorithmSetVersion()
    {
        Type[] engines = [privilegePathEngine.GetType(), intendedReachabilityEngine.GetType(),
            toxicCombinationEngine.GetType(), capabilityToFlowEngine.GetType(), sharedControlBlastRadiusEngine.GetType()];
        return AnalysisDependencyFingerprint.Digest(engines
            .Select(type => new { type.FullName, type.Module.ModuleVersionId }).ToArray());
    }

    private static string SnapshotBinding(AzureInventorySnapshotRecord snapshot) => AnalysisDependencyFingerprint.Digest(new
    {
        snapshot.SnapshotId, snapshot.CapturedUtc, Evidence = SecureNowDependencyInputs.Evidence(snapshot)
    });

    private async Task RunFullSecureNowPipelineAsync(ScopeContext scope, Guid snapshotId, AnalysisExecutionBudget budget)
    {
        const string actor = SecureNowArchitectConstants.SystemActorId;
        AnalysisStageExecutionException? firstFailure = null;

        bool privilegeSucceeded = await RunIndependentAsync("securenow.privilege",
            token => privilegePathEngine.RunAsync(scope, snapshotId, actor, cancellationToken: token));
        bool reachabilitySucceeded = await RunIndependentAsync("securenow.reachability",
            token => intendedReachabilityEngine.RunAsync(scope, snapshotId, actor, cancellationToken: token));
        bool pathsComplete = privilegeSucceeded && reachabilitySucceeded;

        if (pathsComplete)
        {
            await RunIndependentAsync("securenow.toxic",
                token => toxicCombinationEngine.RunAsync(scope, snapshotId, actor, cancellationToken: token));
        }
        else
        {
            budget.RecordNotStarted("securenow.toxic");
        }

        await RunIndependentAsync("securenow.capability_flow",
            token => capabilityToFlowEngine.RunAsync(scope, snapshotId, actor, token));
        await RunIndependentAsync("securenow.shared_control",
            token => sharedControlBlastRadiusEngine.RunAsync(scope, snapshotId, actor, token));

        if (pathsComplete)
        {
            await RunIndependentAsync("securenow.drift",
                token => fourRealityDriftEngine.RunAsync(scope, snapshotId, actor, token));
        }
        else
        {
            budget.RecordNotStarted("securenow.drift");
        }

        if (firstFailure is not null)
        {
            budget.RecordNotStarted("securenow.ranking");
            budget.RecordNotStarted("securenow.cut_point");
            budget.RecordNotStarted("securenow.routing");
            throw firstFailure;
        }

        await RunRankingAndCutPointAnalysisAsync(scope, snapshotId, budget);
        await budget.ExecuteAsync("securenow.routing", token => pathRoutingSyncService.SyncSnapshotAsync(scope, snapshotId, token),
            budget.Token);

        async Task<bool> RunIndependentAsync(string stage, Func<CancellationToken, Task<PrivilegePathEngineResult>> work)
        {
            var (_, failure) = await budget.ExecuteIndependentAsync(stage, work, budget.Token, static result => result.Succeeded);
            firstFailure ??= failure;

            return failure is null;
        }
    }

    private async Task RunDownstreamSecureNowPipelineAsync(ScopeContext scope, Guid snapshotId, AnalysisExecutionBudget budget)
    {
        await budget.ExecuteAsync("securenow.routing", token => pathRoutingSyncService.SyncSnapshotAsync(scope, snapshotId, token),
            budget.Token);
        await RequireEngineAsync(budget, "securenow.drift",
            token => fourRealityDriftEngine.RunAsync(scope, snapshotId, SecureNowArchitectConstants.SystemActorId, token));
        await RunRankingAndCutPointAnalysisAsync(scope, snapshotId, budget);
    }

    private async Task RunRankingAndCutPointAnalysisAsync(ScopeContext scope, Guid snapshotId, AnalysisExecutionBudget budget)
    {
        const string actor = SecureNowArchitectConstants.SystemActorId;
        PathRankingEngineResult ranking = await budget.ExecuteAsync("securenow.ranking",
            token => pathRankingEngine.RunAsync(scope, snapshotId, actor, token), budget.Token,
            succeeded: static result => result.Succeeded);

        if (!ranking.Succeeded)
        {
            budget.RecordNotStarted("securenow.cut_point");
            throw new AnalysisStageExecutionException("securenow.ranking", AnalysisStageOutcome.Failed);
        }

        CutPointAnalysisEngineResult cutPoints = await budget.ExecuteAsync("securenow.cut_point",
            token => cutPointAnalysisEngine.RunAsync(scope, snapshotId, actor, token), budget.Token,
            succeeded: static result => result.Succeeded);

        if (!cutPoints.Succeeded)
            throw new AnalysisStageExecutionException("securenow.cut_point", AnalysisStageOutcome.Failed);
    }

    private static Task<PrivilegePathEngineResult> RunEngineAsync(
        AnalysisExecutionBudget budget, string stage, Func<CancellationToken, Task<PrivilegePathEngineResult>> work) =>
        budget.ExecuteAsync(stage, work, budget.Token, succeeded: static result => result.Succeeded);

    private static async Task RequireEngineAsync(
        AnalysisExecutionBudget budget, string stage, Func<CancellationToken, Task<PrivilegePathEngineResult>> work)
    {
        PrivilegePathEngineResult result = await RunEngineAsync(budget, stage, work);

        if (!result.Succeeded)
            throw new AnalysisStageExecutionException(stage, AnalysisStageOutcome.Failed);
    }
}
