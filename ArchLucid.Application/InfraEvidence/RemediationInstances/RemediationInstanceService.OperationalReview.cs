using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging.Abstractions;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public sealed partial class RemediationInstanceService
{
    public async Task<RemediationInstanceOperationResult> PrepareOperationalPlanStepAsync(ScopeContext scope, Guid planId, Guid instanceId,
        string actorKey, CancellationToken cancellationToken = default)
    {
        var (current, issue) = await ResolveOperationalPlanAsync(scope, planId, actorKey,
            OperationalPlanReviewIntent.Prepare, null, cancellationToken);
        if (current is null)
            return await DenyOperationalReviewAsync(scope, planId, instanceId, actorKey, issue, null, cancellationToken);

        var plan = current.Dossier.Plan;
        var instance = await RequireInstance(scope, instanceId, cancellationToken);
        var step = FindStep(plan, instanceId);
        if (instance is null || step is null || !MatchesInstance(plan, step, instance) || !SameActor(plan.PreparedByActorKey, actorKey)
            || !SameActor(instance.CreatedByActorKey, actorKey) || instance.Status != RemediationInstanceStatus.PreflightPassed
            || instance.RowVersion is not { Length: 8 })
            return await DenyOperationalReviewAsync(scope, planId, instanceId, actorKey, "operational-step-preflight-or-owner-mismatch", null, cancellationToken);

        var binding = CreateBinding(current, step);
        var existing = OperationalPlanReviewBinding.Read(instance.PreflightResultJson);
        if (existing.Managed && existing.Marker != binding)
            return await DenyOperationalReviewAsync(scope, planId, instanceId, actorKey, "operational-binding-immutable-start-fresh-preflight",
                null, cancellationToken);
        if (existing.Marker == binding)
            return Succeeded(instanceId, RemediationInstanceStatus.PreflightPassed);

        string? attached = OperationalPlanReviewBinding.Attach(instance.PreflightResultJson, binding);
        if (attached is null || !RemediationInstancePreflightEvaluator.MatchesRecordedTarget(attached, step.ResourceId))
            return await DenyOperationalReviewAsync(scope, planId, instanceId, actorKey, "stored-instance-preflight-not-established", null, cancellationToken);

        if (operationalReviewClock!.GetUtcNow() >= binding.ReviewBeforeUtc)
        {
            await WriteOperationalReviewAuditAsync(scope, planId, instanceId, actorKey, "binding-requested", binding.DossierSha256, null, cancellationToken);
            return await DenyOperationalReviewAsync(scope, planId, instanceId, actorKey, "operational-plan-review-window-expired", null, cancellationToken);
        }

        var updated = ToMutation(instance) with { PreflightResultJson = attached, UpdatedUtc = operationalReviewClock.GetUtcNow().UtcDateTime };
        await CommitOperationalBindingWithRequiredAuditAsync(
            scope, planId, instanceId, actorKey, binding.DossierSha256, updated, cancellationToken);
        return Succeeded(instanceId, RemediationInstanceStatus.PreflightPassed);
    }

    public async Task<RemediationInstanceOperationResult> ApproveEmergencyOperationalStepAsync(ScopeContext scope, Guid instanceId,
        string actorKey, EmergencyOperationalReview emergency, CancellationToken cancellationToken = default)
    {
        var instance = await RequireInstance(scope, instanceId, cancellationToken);
        var marker = OperationalPlanReviewBinding.Read(instance?.PreflightResultJson).Marker;
        if (instance is null || marker is null)
            return await DenyOperationalReviewAsync(scope, Guid.Empty, instanceId, actorKey, "emergency-review-requires-bound-step", emergency, cancellationToken);
        if (emergency is null || !Token(emergency.IncidentId, 128) || !Hash(emergency.ReasonSha256))
            return await DenyOperationalReviewAsync(scope, marker.PlanId, instanceId, actorKey, "emergency-incident-or-reason-required", emergency, cancellationToken);
        return await ReviewBoundOperationalStepAsync(scope, instance, actorKey, marker, emergency, cancellationToken);
    }

    public async Task<OperationalPlanDisposition> ReadOperationalPlanDispositionAsync(ScopeContext scope, Guid planId, string actorKey,
        CancellationToken cancellationToken = default)
    {
        var (current, issue) = await ResolveOperationalPlanAsync(scope, planId, actorKey,
            OperationalPlanReviewIntent.Inspect, null, cancellationToken);
        if (current is null)
            return new(OperationalPlanDispositionKind.CandidateAdvice, null, [new(issue)]);

        var plan = current.Dossier.Plan;
        bool allApproved = true;
        foreach (var step in plan.Stages.SelectMany(stage => stage.Steps))
        {
            var instance = await RequireInstance(scope, step.InstanceId, cancellationToken);
            if (instance is null || !MatchesInstance(plan, step, instance)
                || OperationalPlanReviewBinding.Read(instance.PreflightResultJson).Marker != CreateBinding(current, step))
                return new(OperationalPlanDispositionKind.CandidateAdvice, current.Pin.DossierSha256,
                    [new("operational-step-binding-unavailable-or-changed")]);
            if (instance.Status != RemediationInstanceStatus.Approved
                || !await HasExactOperationalApprovalAsync(scope, instance, current, step, cancellationToken))
                allApproved = false;
        }

        // The dossier may expire while waiting for the scoped evidence reads.
        if (operationalReviewClock!.GetUtcNow() >= current.ReviewBeforeUtc)
            return new(OperationalPlanDispositionKind.CandidateAdvice, current.Pin.DossierSha256, [new("operational-plan-review-window-expired")]);
        return allApproved ? new(OperationalPlanDispositionKind.ApprovedAdvisoryPlan, current.Pin.DossierSha256, [])
            : new(OperationalPlanDispositionKind.ReadyForHumanReview, current.Pin.DossierSha256,
                [new("all-operational-steps-require-current-atomic-human-approval")]);
    }

    private async Task<RemediationInstanceOperationResult> ReviewBoundOperationalStepAsync(ScopeContext scope,
        RemediationInstanceRecord instance, string actorKey, OperationalPlanReviewBinding.Marker marker,
        EmergencyOperationalReview? emergency, CancellationToken cancellationToken)
    {
        var intent = emergency is null ? OperationalPlanReviewIntent.Approve : OperationalPlanReviewIntent.EmergencyApprove;
        var (current, issue) = await ResolveOperationalPlanAsync(scope, marker.PlanId, actorKey, intent, emergency, cancellationToken);
        if (current is null)
            return await DenyOperationalReviewAsync(scope, marker.PlanId, instance.InstanceId, actorKey, issue, emergency, cancellationToken);

        var plan = current.Dossier.Plan;
        var step = FindStep(plan, instance.InstanceId);
        if (step is null || !MatchesInstance(plan, step, instance) || CreateBinding(current, step) != marker)
            return await DenyOperationalReviewAsync(scope, marker.PlanId, instance.InstanceId, actorKey,
                "operational-plan-evidence-policy-or-step-changed", emergency, cancellationToken);

        if (SameActor(plan.PreparedByActorKey, actorKey) || SameActor(instance.CreatedByActorKey, actorKey)
            || instance.Status != RemediationInstanceStatus.PreflightPassed || instance.RowVersion is not { Length: 8 })
            return await DenyOperationalReviewAsync(scope, marker.PlanId, instance.InstanceId, actorKey,
                "independent-operational-reviewer-and-current-preflight-required", emergency, cancellationToken);

        // Required audit for a successful approval co-commits with CommitApprovalInScopeAsync (TB-956).
        var (rechecked, recheckIssue) = await ResolveOperationalPlanAsync(scope, marker.PlanId, actorKey, intent, emergency, cancellationToken);
        if (rechecked is null || rechecked.Pin != current.Pin)
            return await DenyOperationalReviewAsync(scope, marker.PlanId, instance.InstanceId, actorKey,
                rechecked is null ? recheckIssue : "operational-plan-evidence-changed-during-review", emergency, cancellationToken);

        var result = await ApproveLoadedAsync(scope, instance, actorKey, new(marker, emergency), cancellationToken);
        if (!result.Succeeded)
            return await DenyOperationalReviewAsync(scope, marker.PlanId, instance.InstanceId, actorKey,
                "operational-approval-preconditions-no-longer-hold", emergency, cancellationToken);
        return result;
    }

    private async Task<(CurrentOperationalPlan? Plan, string Issue)> ResolveOperationalPlanAsync(ScopeContext scope, Guid planId,
        string actorKey, OperationalPlanReviewIntent intent, EmergencyOperationalReview? emergency, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (operationalReviewAuthority is null || operationalReviewClock is null || planId == Guid.Empty || !Token(actorKey, 256)
            || scope is null || scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
            return (null, "current-operational-review-authority-unavailable");

        ProjectScopeKey project = scope.ToProjectScopeKey();
        AuthorizedOperationalPlan? trusted;
        try
        {
            trusted = await operationalReviewAuthority.ResolveAsync(project, planId, actorKey, intent, emergency, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return (null, "current-operational-review-authority-unavailable");
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (trusted is not { Pin: { Scope: not null } pin, Dossier: not null } || trusted.Intent != intent || !SameActor(trusted.ActorKey, actorKey)
            || pin.PlanId != planId || pin.Scope.Project != project || Capture(trusted.Dossier) is not { } capture || capture.Pin != pin)
            return (null, "operational-plan-or-reviewer-not-authorized");

        var advice = Evaluate(pin, capture.Dossier, operationalReviewClock.GetUtcNow());
        if (advice.State != State.ReadyForHumanReview || advice.ReviewBeforeUtc is not DateTimeOffset readyUntil)
            return (null, advice.Issues.FirstOrDefault()?.Code ?? "current-operational-preflight-not-passing");

        // Do not trust a still-valid receipt on a now superseded inventory snapshot.
        var snapshot = await snapshotRepository.TryGetBySnapshotIdAsync(scope, pin.Scope.SnapshotId, cancellationToken);
        if (snapshot is null || snapshot.SnapshotId != pin.Scope.SnapshotId || string.IsNullOrWhiteSpace(snapshot.SubscriptionId))
            return (null, "operational-inventory-snapshot-unavailable");
        var (latest, _) = await snapshotRepository.ListSnapshotsAsync(scope, 1, 1, snapshot.SubscriptionId, cancellationToken);
        if (latest.Count != 1 || latest[0].SnapshotId != snapshot.SnapshotId)
            return (null, "operational-inventory-snapshot-superseded");

        return operationalReviewClock.GetUtcNow() < readyUntil
            ? (new(pin, capture.Dossier, readyUntil), "")
            : (null, "operational-plan-review-window-expired");
    }

    private async Task<bool> HasExactOperationalApprovalAsync(ScopeContext scope, RemediationInstanceRecord instance,
        CurrentOperationalPlan current, Step step, CancellationToken cancellationToken)
    {
        if (instance.ApprovedUtc is not DateTime approved || approved.Kind != DateTimeKind.Utc && approved.Kind != DateTimeKind.Unspecified
            || new DateTimeOffset(DateTime.SpecifyKind(approved, DateTimeKind.Utc)) >= current.ReviewBeforeUtc
            || approved.Ticks > operationalReviewClock!.GetUtcNow().UtcTicks || string.IsNullOrWhiteSpace(instance.ApprovedByActorKey)
            || SameActor(instance.ApprovedByActorKey, instance.CreatedByActorKey)
            || SameActor(instance.ApprovedByActorKey, current.Dossier.Plan.PreparedByActorKey))
            return false;
        var rows = await instanceRepository.ListEvidenceByInstanceInScopeAsync(scope.ToProjectScopeKey(), instance.InstanceId, cancellationToken);
        var approvals = rows.Where(row => row.Phase == RemediationEvidencePhase.Approval).Take(2).ToArray();
        if (approvals.Length != 1 || approvals[0].TenantId != scope.TenantId || approvals[0].InstanceId != instance.InstanceId
            || approvals[0].CreatedUtc != approved || !SameActor(approvals[0].ActorKey, instance.ApprovedByActorKey) || string.IsNullOrEmpty(approvals[0].PayloadJson))
            return false;

        try
        {
            var proof = JsonSerializer.Deserialize<ExecutionApprovalProof>(approvals[0].PayloadJson, AuditJsonSerializationOptions.Instance);
            return proof is not null && proof.Kind == "remediation-instance-approval-provenance" && proof.SchemaVersion == "1.0.0"
                && proof.InstanceId == instance.InstanceId && proof.TenantId == scope.TenantId && proof.WorkspaceId == scope.WorkspaceId
                && proof.ProjectId == scope.ProjectId && proof.FindingId == step.FindingId && proof.PatternId == instance.PatternId
                && proof.PatternVersionId == step.PatternVersionId && proof.FrozenPatternVersion == instance.FrozenPatternVersion
                && proof.PreflightSnapshotId == current.Pin.Scope.SnapshotId && SameActor(proof.ApprovedByActorKey, instance.ApprovedByActorKey)
                && proof.PreflightResultSha256 == PreflightResultHash(instance.PreflightResultJson!)
                && proof.OperationalReview is { } review && review.Marker == CreateBinding(current, step)
                && (review.Emergency is not { } emergency || Token(emergency.IncidentId, 128) && Hash(emergency.ReasonSha256));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private async Task<RemediationInstanceOperationResult> DenyOperationalReviewAsync(ScopeContext scope, Guid planId,
        Guid instanceId, string actorKey, string reason, EmergencyOperationalReview? emergency, CancellationToken cancellationToken)
    {
        await WriteOperationalReviewAuditAsync(scope, planId, instanceId, actorKey, reason, null, emergency, cancellationToken);
        return Blocked(reason);
    }

    private async Task CommitOperationalBindingWithRequiredAuditAsync(
        ScopeContext scope,
        Guid planId,
        Guid instanceId,
        string actorKey,
        string dossierSha256,
        RemediationInstanceMutation mutation,
        CancellationToken cancellationToken)
    {
        AuditEvent auditEvent = BuildOperationalReviewAuditEvent(
            scope, planId, instanceId, actorKey, "binding-requested", dossierSha256, null);
        string operationLabel =
            $"RemediationOperationalPlanReviewDecision:{LogSanitizer.Sanitize(instanceId.ToString("N"))}";
        ProjectScopeKey project = scope.ToProjectScopeKey();

        if (_unitOfWorkFactory is null)
        {
            await instanceRepository.UpdateInScopeAsync(project, mutation, cancellationToken);
            await DurableAuditLogRetry.LogOrThrowAsync(
                ct => auditService.LogAsync(auditEvent, ct),
                operationalReviewLogger ?? NullLogger<RemediationInstanceService>.Instance,
                operationLabel,
                cancellationToken,
                auditEventTypeForMetrics: AuditEventTypes.RemediationOperationalPlanReviewDecision);
            return;
        }

        await using IArchLucidUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        if (uow.SupportsExternalTransaction)
        {
            try
            {
                await instanceRepository.UpdateInScopeAsync(
                    project, mutation, cancellationToken, uow.Connection, uow.Transaction);
                await auditService.LogAsync(auditEvent, uow, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                await uow.CommitAsync(cancellationToken);
            }
            catch
            {
                await uow.RollbackAsync(cancellationToken);
                throw;
            }

            return;
        }

        await instanceRepository.UpdateInScopeAsync(project, mutation, cancellationToken);
        await DurableAuditLogRetry.LogOrThrowAsync(
            ct => auditService.LogAsync(auditEvent, ct),
            operationalReviewLogger ?? NullLogger<RemediationInstanceService>.Instance,
            operationLabel,
            cancellationToken,
            auditEventTypeForMetrics: AuditEventTypes.RemediationOperationalPlanReviewDecision);
    }

    private async Task CommitOperationalApprovalWithRequiredAuditAsync(
        ScopeContext scope,
        RemediationInstanceMutation mutation,
        RemediationEvidenceRecord evidence,
        OperationalPlanReviewBinding.Review operationalReview,
        CancellationToken cancellationToken)
    {
        OperationalPlanReviewBinding.Marker marker = operationalReview.Marker;
        AuditEvent auditEvent = BuildOperationalReviewAuditEvent(
            scope,
            marker.PlanId,
            mutation.InstanceId,
            mutation.ApprovedByActorKey!,
            "approval-commit-requested",
            marker.DossierSha256,
            operationalReview.Emergency);
        string operationLabel =
            $"RemediationOperationalPlanReviewDecision:{LogSanitizer.Sanitize(mutation.InstanceId.ToString("N"))}";
        ProjectScopeKey project = scope.ToProjectScopeKey();

        if (_unitOfWorkFactory is null)
        {
            await instanceRepository.CommitApprovalInScopeAsync(project, mutation, evidence, cancellationToken);
            await DurableAuditLogRetry.LogOrThrowAsync(
                ct => auditService.LogAsync(auditEvent, ct),
                operationalReviewLogger ?? NullLogger<RemediationInstanceService>.Instance,
                operationLabel,
                cancellationToken,
                auditEventTypeForMetrics: AuditEventTypes.RemediationOperationalPlanReviewDecision);
            return;
        }

        await using IArchLucidUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        if (uow.SupportsExternalTransaction)
        {
            try
            {
                await instanceRepository.CommitApprovalInScopeAsync(
                    project, mutation, evidence, cancellationToken, uow.Connection, uow.Transaction);
                await auditService.LogAsync(auditEvent, uow, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                await uow.CommitAsync(cancellationToken);
            }
            catch
            {
                await uow.RollbackAsync(cancellationToken);
                throw;
            }

            return;
        }

        await instanceRepository.CommitApprovalInScopeAsync(project, mutation, evidence, cancellationToken);
        await DurableAuditLogRetry.LogOrThrowAsync(
            ct => auditService.LogAsync(auditEvent, ct),
            operationalReviewLogger ?? NullLogger<RemediationInstanceService>.Instance,
            operationLabel,
            cancellationToken,
            auditEventTypeForMetrics: AuditEventTypes.RemediationOperationalPlanReviewDecision);
    }

    private async Task WriteOperationalReviewAuditAsync(ScopeContext scope, Guid planId, Guid instanceId,
        string actorKey, string outcome, string? dossierSha256, EmergencyOperationalReview? emergency, CancellationToken cancellationToken)
    {
        if (operationalReviewClock is null || !Token(actorKey, 256) || scope is null || scope.TenantId == Guid.Empty
            || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
            return;

        AuditEvent row = BuildOperationalReviewAuditEvent(
            scope, planId, instanceId, actorKey, outcome, dossierSha256, emergency);
        await DurableAuditLogRetry.LogOrThrowAsync(ct => auditService.LogAsync(row, ct),
            operationalReviewLogger ?? NullLogger<RemediationInstanceService>.Instance,
            "operational-plan-review", cancellationToken, auditEventTypeForMetrics: AuditEventTypes.RemediationOperationalPlanReviewDecision);
    }

    private AuditEvent BuildOperationalReviewAuditEvent(ScopeContext scope, Guid planId, Guid instanceId,
        string actorKey, string outcome, string? dossierSha256, EmergencyOperationalReview? emergency)
    {
        return new AuditEvent
        {
            EventType = AuditEventTypes.RemediationOperationalPlanReviewDecision,
            ActorUserId = actorKey,
            ActorUserName = actorKey,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            OccurredUtc = operationalReviewClock!.GetUtcNow().UtcDateTime,
            DataJson = JsonSerializer.Serialize(new
            {
                planId, instanceId, outcome, dossierSha256, emergency = emergency is not null,
                incidentId = Token(emergency?.IncidentId, 128) ? emergency!.IncidentId : null,
                reasonSha256 = Hash(emergency?.ReasonSha256) ? emergency!.ReasonSha256 : null,
            }, AuditJsonSerializationOptions.Instance),
        };
    }

    private static bool MatchesInstance(Plan plan, Step step, RemediationInstanceRecord instance) =>
        plan.Scope.Project.Matches(instance.TenantId, instance.WorkspaceId, instance.ProjectId) && instance.InstanceId == step.InstanceId
        && instance.FindingId == step.FindingId && instance.PatternVersionId == step.PatternVersionId && instance.CloudResourceId == step.ResourceId
        && instance.PreflightSnapshotId == plan.Scope.SnapshotId;

    private static Step? FindStep(Plan plan, Guid instanceId) => plan.Stages.SelectMany(stage => stage.Steps).SingleOrDefault(x => x.InstanceId == instanceId);

    private static OperationalPlanReviewBinding.Marker CreateBinding(CurrentOperationalPlan current, Step step) =>
        new(current.Pin.PlanId, current.Pin.PlanSha256, current.Pin.DossierSha256, step.Id, current.ReviewBeforeUtc);
    private static bool SameActor(string? left, string? right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    private static string PreflightResultHash(string json) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

    private sealed record CurrentOperationalPlan(AuthorityPin Pin, Dossier Dossier, DateTimeOffset ReviewBeforeUtc);
}
