using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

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
}
