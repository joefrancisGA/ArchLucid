using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Serialization;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>Current host authorization and independently resolved planning evidence. Never backed by request JSON.</summary>
public interface IOperationalPlanReviewAuthority
{
    Task<AuthorizedOperationalPlan?> ResolveAsync(ProjectScopeKey scope, Guid planId, string actorKey,
        OperationalPlanReviewIntent intent, EmergencyOperationalReview? emergency, CancellationToken cancellationToken);
}

/// <summary>
/// Trusted host-side source. Read current approved evidence and the active plan-specific role, deny
/// non-human principals for review, and independently verify a current incident grant for emergency
/// intent. Never mint a current pin from the plan material submitted for review.
/// </summary>
public interface IReviewedOperationalPlanSource
{
    Task<AuthorizedOperationalPlan?> ReadForActorAsync(ProjectScopeKey scope, Guid planId, string actorKey,
        OperationalPlanReviewIntent intent, EmergencyOperationalReview? emergency, CancellationToken cancellationToken);
}

public enum OperationalPlanReviewIntent { Prepare, Inspect, Approve, EmergencyApprove }
public sealed record EmergencyOperationalReview(string IncidentId, string ReasonSha256);
public sealed record AuthorizedOperationalPlan(string ActorKey, OperationalPlanReviewIntent Intent, AuthorityPin Pin, Dossier Dossier);

public enum OperationalPlanDispositionKind { CandidateAdvice, ReadyForHumanReview, ApprovedAdvisoryPlan }

public sealed record OperationalPlanDisposition(OperationalPlanDispositionKind State, string? DossierSha256, IReadOnlyList<Issue> Issues)
{
    public bool ExecutionObserved => false;
    public bool AuthorizesExecution => false;
}

public interface IRemediationOperationalPlanReview
{
    Task<RemediationInstanceOperationResult> PrepareOperationalPlanStepAsync(ScopeContext scope, Guid planId, Guid instanceId,
        string actorKey, CancellationToken cancellationToken = default);

    Task<RemediationInstanceOperationResult> ApproveEmergencyOperationalStepAsync(ScopeContext scope, Guid instanceId,
        string actorKey, EmergencyOperationalReview emergency, CancellationToken cancellationToken = default);

    Task<OperationalPlanDisposition> ReadOperationalPlanDispositionAsync(ScopeContext scope, Guid planId, string actorKey,
        CancellationToken cancellationToken = default);
}

internal static class OperationalPlanReviewBinding
{
    private const string Key = "operationalPlanReview";

    internal sealed record Marker(Guid PlanId, string PlanSha256, string DossierSha256, string StepId, DateTimeOffset ReviewBeforeUtc);
    internal sealed record Review(Marker Marker, EmergencyOperationalReview? Emergency);

    /// <summary>Malformed stored inputs must not fall back to legacy approval or wave assignment.</summary>
    internal static (bool Managed, Marker? Marker) Read(string? json)
    {
        if (string.IsNullOrEmpty(json))
            return (false, null);
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return (true, null);
            var entries = doc.RootElement.EnumerateObject().Where(property =>
                property.Name.Equals(Key, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            if (entries.Length == 0)
                return (false, null);
            if (entries.Length != 1 || !entries[0].NameEquals(Key))
                return (true, null);
            var marker = entries[0].Value.Deserialize<Marker>();
            return (true, marker is { PlanId: var planId } && planId != Guid.Empty && Hash(marker.PlanSha256)
                && Hash(marker.DossierSha256) && Token(marker.StepId, 128) && marker.ReviewBeforeUtc.Offset == TimeSpan.Zero ? marker : null);
        }
        catch (JsonException)
        {
            return (true, null);
        }
    }

    internal static string? Attach(string? json, Marker marker)
    {
        if (Read(json).Managed || string.IsNullOrEmpty(json))
            return null;
        if (JsonNode.Parse(json) is not JsonObject document
            || document["passed"] is not JsonValue passedValue || !passedValue.TryGetValue(out bool passed) || !passed)
            return null;
        document[Key] = JsonSerializer.SerializeToNode(marker);
        return document.ToJsonString();
    }

    internal static bool MatchesInstance(Plan plan, Step step, RemediationInstanceRecord instance) =>
        plan.Scope.Project.Matches(instance.TenantId, instance.WorkspaceId, instance.ProjectId) && instance.InstanceId == step.InstanceId
        && instance.FindingId == step.FindingId && instance.PatternVersionId == step.PatternVersionId && instance.CloudResourceId == step.ResourceId
        && instance.PreflightSnapshotId == plan.Scope.SnapshotId;

    internal static bool TryGetApprovalTime(RemediationInstanceRecord instance, Marker marker, string preparedByActorKey,
        DateTimeOffset now, out DateTime approved)
    {
        approved = instance.ApprovedUtc.GetValueOrDefault();
        if (instance.ApprovedUtc is null || approved.Kind != DateTimeKind.Utc && approved.Kind != DateTimeKind.Unspecified
            || new DateTimeOffset(DateTime.SpecifyKind(approved, DateTimeKind.Utc)) >= marker.ReviewBeforeUtc
            || approved.Ticks > now.UtcTicks || string.IsNullOrWhiteSpace(instance.ApprovedByActorKey)
            || SameActor(instance.ApprovedByActorKey, instance.CreatedByActorKey)
            || SameActor(instance.ApprovedByActorKey, preparedByActorKey))
            return false;
        return true;
    }

    internal static bool HasExactApproval(ProjectScopeKey scope, RemediationInstanceRecord instance, Guid snapshotId,
        Marker marker, DateTime approved, IReadOnlyList<RemediationEvidenceRecord> rows)
    {
        var approvals = rows.Where(row => row.Phase == RemediationEvidencePhase.Approval).Take(2).ToArray();
        if (approvals.Length != 1 || approvals[0].TenantId != scope.TenantId || approvals[0].InstanceId != instance.InstanceId
            || approvals[0].CreatedUtc != approved || !SameActor(approvals[0].ActorKey, instance.ApprovedByActorKey) || string.IsNullOrEmpty(approvals[0].PayloadJson))
            return false;

        try
        {
            var proof = JsonSerializer.Deserialize<ExecutionApprovalProof>(approvals[0].PayloadJson, AuditJsonSerializationOptions.Instance);
            return proof is not null && proof.Kind == "remediation-instance-approval-provenance" && proof.SchemaVersion == "1.0.0"
                && proof.InstanceId == instance.InstanceId && proof.TenantId == scope.TenantId && proof.WorkspaceId == scope.WorkspaceId
                && proof.ProjectId == scope.ProjectId && proof.FindingId == instance.FindingId && proof.PatternId == instance.PatternId
                && proof.PatternVersionId == instance.PatternVersionId && proof.FrozenPatternVersion == instance.FrozenPatternVersion
                && proof.PreflightSnapshotId == snapshotId && SameActor(proof.ApprovedByActorKey, instance.ApprovedByActorKey)
                && proof.PreflightResultSha256 == PreflightResultHash(instance.PreflightResultJson!)
                && proof.OperationalReview is { } review && review.Marker == marker
                && (review.Emergency is not { } emergency || Token(emergency.IncidentId, 128) && Hash(emergency.ReasonSha256));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool SameActor(string? left, string? right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static string PreflightResultHash(string json) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

    internal sealed record ExecutionApprovalProof(
        string SchemaVersion, string Kind, Guid InstanceId, Guid TenantId, Guid WorkspaceId, Guid ProjectId,
        Guid FindingId, Guid PatternId, Guid PatternVersionId, string FrozenPatternVersion, Guid PreflightSnapshotId,
        string PreflightResultSha256, string ApprovedByActorKey, Review? OperationalReview = null);
}
