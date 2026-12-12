using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Configuration;

using static ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingReadiness;

namespace ArchLucid.Api.Security;

internal sealed record ApprovedRemediationWindow(Guid ApprovalId, DateTimeOffset FromUtc, DateTimeOffset ToUtc);

internal sealed record RemediationRollbackRehearsal(
    string Purpose, int SchemaVersion, Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid InstanceId,
    Guid TargetId, Guid PatternVersionId, Guid EvidenceId, DateTimeOffset IssuedAt, DateTimeOffset TestedAt,
    DateTimeOffset ExpiresAt, string BaselineSha256, string ChangedSha256, string RestoredSha256,
    ApprovedRemediationWindow? ApprovedWindow);

/// <summary>Reads an independently signed disposable rehearsal for one exact frozen action.</summary>
internal sealed class SignedRemediationTimingAdvisoryReader(IConfiguration configuration, TimeProvider clock,
    IOperationalPlanReviewAuthority? planAuthority = null, IProjectScopedRemediationInstanceRepository? instances = null,
    IActorContext? actors = null)
    : IRemediationTimingAdvisoryReader, IEvidenceReader
{
    internal const string Section = "InfraEvidence:RemediationRollbackEvidence";
    internal const string Purpose = "archlucid.infra-evidence.remediation-rollback-rehearsal";
    internal const string FileSuffix = ".rollback-rehearsal.json";
    private static readonly TimeSpan MaximumValidity = TimeSpan.FromHours(24);

    private static readonly JsonSerializerOptions Wire = new()
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public async Task<RemediationTimingAdvisory?> ReadAsync(ProjectScopeKey project, Guid instanceId, Guid targetId,
        Guid patternVersionId, string recommendation, CancellationToken cancellationToken)
    {
        var review = await ReadReviewAsync(new(project, instanceId, targetId, patternVersionId), recommendation,
            clock, this, cancellationToken);
        return new(review.Recommendation, review.Window.ToString(), review.Rollback.ToString(), review.TimingAndRollbackReady);
    }

    public async Task<RemediationTimingAdvisory> ReadForPlanAsync(ProjectScopeKey project, RemediationInstanceRecord instance,
        CancellationToken cancellationToken)
    {
        RemediationTimingAdvisory hold = new("Do not start the next rollout step until its timing evidence is verified.",
            nameof(WindowStatus.Unverified), nameof(RollbackStatus.Unverified), false);
        try
        {
            return await ReadBoundPlanAsync(project, instance, hold, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // An unavailable advisory dependency must not hide the instance's retained verification.
            return hold;
        }
    }

    private async Task<RemediationTimingAdvisory> ReadBoundPlanAsync(ProjectScopeKey project, RemediationInstanceRecord instance,
        RemediationTimingAdvisory hold, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var binding = OperationalPlanReviewBinding.Read(instance.PreflightResultJson).Marker;
        if (binding is null || planAuthority is null || instances is null || actors is null
            || !project.Matches(instance.TenantId, instance.WorkspaceId, instance.ProjectId))
            return hold;

        // Inspect reuses signed dossier provenance, the scoped human grant, and the current FND-120 policy pins.
        // Do not use the approval/disposition service here: its deadline ends before rollout begins.
        var reviewed = await planAuthority.ResolveAsync(project, binding.PlanId, actors.GetActorId(),
            OperationalPlanReviewIntent.Inspect, null, cancellationToken);
        if (reviewed is null || reviewed.Pin.PlanSha256 != binding.PlanSha256 || reviewed.Pin.DossierSha256 != binding.DossierSha256)
            return hold;

        var plan = reviewed.Dossier.Plan;
        var anchor = plan.Stages.SelectMany(stage => stage.Steps).SingleOrDefault(step => step.Id == binding.StepId);
        if (anchor is null || !OperationalPlanReviewBinding.MatchesInstance(plan, anchor, instance))
            return hold;

        foreach (var stage in plan.Stages)
        foreach (var step in stage.Steps)
        {
            var pending = hold with { Recommendation = $"Do not start rollout step '{step.Id}'. Its timing evidence could not be verified." };
            var row = step.InstanceId == instance.InstanceId ? instance :
                await instances.TryGetByIdInScopeAsync(project, step.InstanceId, cancellationToken);
            var marker = binding with { StepId = step.Id };
            if (row is null || !OperationalPlanReviewBinding.MatchesInstance(plan, step, row)
                || OperationalPlanReviewBinding.Read(row.PreflightResultJson).Marker != marker)
                return pending;

            var evidence = await instances.ListEvidenceByInstanceInScopeAsync(project, row.InstanceId, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var now = clock.GetUtcNow();
            if (!OperationalPlanReviewBinding.TryGetApprovalTime(row, marker, plan.PreparedByActorKey, now, out DateTime approved)
                || !OperationalPlanReviewBinding.HasExactApproval(project, row, plan.Scope.SnapshotId, marker, approved, evidence))
                return pending;

            if (row.Status is RemediationInstanceStatus.Verified or RemediationInstanceStatus.Closed
                && row.VerifiedUtc is { } verified && verified.Kind is DateTimeKind.Utc or DateTimeKind.Unspecified
                && verified.Ticks >= approved.Ticks && verified.Ticks <= now.UtcTicks)
                continue;

            // Never describe a step that is already underway, failed verification, or was closed as ready to start.
            if (row.Status != RemediationInstanceStatus.Approved)
                return pending;

            // Reuse the existing preflight/maintenance evaluator at the recorded human approval time.
            // Separately compare server time against this stage's half-open window, after evidence I/O.
            var atApproval = OperationalPlanPreflight.Evaluate(reviewed.Pin, reviewed.Dossier,
                new DateTimeOffset(DateTime.SpecifyKind(approved, DateTimeKind.Utc)));
            var approvalId = evidence.Single(item => item.Phase == RemediationEvidencePhase.Approval).EvidenceId;
            if (atApproval.ReviewBeforeUtc != marker.ReviewBeforeUtc || approvalId == Guid.Empty)
                return pending;

            var action = new ActionScope(project, step.InstanceId, step.ResourceId, step.PatternVersionId);
            var rehearsal = await ((IEvidenceReader)this).ReadAsync(action, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            now = clock.GetUtcNow();
            var review = Evaluate(action, pending.Recommendation, now,
                new(action, approvalId, stage.Window.FromUtc, stage.Window.ToUtc), rehearsal?.Rollback);
            bool evidenceCurrent = reviewed.Dossier.Receipts.All(receipt => receipt.ObservedUtc <= now && now < receipt.ExpiresUtc);
            bool ready = review.TimingAndRollbackReady && evidenceCurrent;
            string advice = review.Window == WindowStatus.Outside
                ? $"Do not start rollout step '{step.Id}'. It is outside its approved maintenance window."
                : ready
                    ? $"Rollout step '{step.Id}' is within its approved maintenance window. This does not authorize execution."
                    : $"Do not start rollout step '{step.Id}'. Required timing or rollback evidence is not current.";
            return new(advice, review.Window.ToString(), review.Rollback.ToString(), ready);
        }

        return hold with { Recommendation = "No remaining rollout step was found in the reviewed plan." };
    }

    async Task<ScopedEvidence?> IEvidenceReader.ReadAsync(ActionScope scope, CancellationToken cancellationToken)
    {
        var project = scope.Project;
        var hasSeparatePlanReviewKey = HasSeparatePlanReviewKey(project);
        if (!hasSeparatePlanReviewKey)
            return null;

        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, FileSuffix,
            project.TenantId, project.WorkspaceId, project.ProjectId, scope.InstanceId, cancellationToken);
        if (verified is null || !hasSeparatePlanReviewKey)
            return null;

        try
        {
            var proof = JsonSerializer.Deserialize<RemediationRollbackRehearsal>(verified.Payload, Wire);
            if (proof is not { Purpose: Purpose, SchemaVersion: 1 }
                || !project.Matches(proof.TenantId, proof.WorkspaceId, proof.ProjectId)
                || scope.InstanceId != proof.InstanceId || scope.TargetId != proof.TargetId || scope.PatternVersionId != proof.PatternVersionId
                || proof.EvidenceId == Guid.Empty
                || proof.TestedAt.Offset != TimeSpan.Zero || proof.IssuedAt.Offset != TimeSpan.Zero
                || proof.ExpiresAt.Offset != TimeSpan.Zero || proof.TestedAt > proof.IssuedAt
                || proof.IssuedAt > clock.GetUtcNow() || proof.IssuedAt >= proof.ExpiresAt
                || proof.ExpiresAt - proof.TestedAt > MaximumValidity
                || !IsDigest(proof.BaselineSha256) || !IsDigest(proof.ChangedSha256) || !IsDigest(proof.RestoredSha256)
                || string.Equals(proof.BaselineSha256, proof.ChangedSha256, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(proof.BaselineSha256, proof.RestoredSha256, StringComparison.OrdinalIgnoreCase))
                return null;

            cancellationToken.ThrowIfCancellationRequested();
            var approved = proof.ApprovedWindow;
            ApprovedWindow? window = approved is not null && approved.ApprovalId != Guid.Empty
                && approved.FromUtc.Offset == TimeSpan.Zero && approved.ToUtc.Offset == TimeSpan.Zero
                && approved.FromUtc < approved.ToUtc
                ? new(scope, approved.ApprovalId, approved.FromUtc, approved.ToUtc)
                : null;
            // Keep a correctly bound but expired receipt available so the advisory can explain the hold.
            return new(window, new(scope, proof.EvidenceId, proof.TestedAt, proof.ExpiresAt));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private bool HasSeparatePlanReviewKey(ProjectScopeKey scope)
    {
        string keyPath = $"Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}:PublicKeyBase64";
        string? planReviewKey = configuration.GetSection("InfraEvidence:ReviewedOperationalPlans")[keyPath];
        if (planReviewKey is null)
            return true;

        string? rollbackKey = configuration.GetSection(Section)[keyPath];
        if (planReviewKey is not { Length: > 0 and <= 684 } || rollbackKey is not { Length: > 0 and <= 684 })
            return false;

        try
        {
            return !Convert.FromBase64String(planReviewKey).SequenceEqual(Convert.FromBase64String(rollbackKey));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsDigest(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigit);
}
