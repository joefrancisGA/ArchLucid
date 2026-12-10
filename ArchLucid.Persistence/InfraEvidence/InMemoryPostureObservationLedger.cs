using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Persistence.InfraEvidence;

/// <summary>In-memory posture observations for demo/dev hosts. SQL remains the durable ledger.</summary>
public sealed class InMemoryPostureObservationLedger(IScopeContextProvider scopes)
    : IPostureObservationLedger, IPostureBaselineAdoption, IPostureBaselineHistory
{
    private readonly object _gate = new();
    private readonly Dictionary<ObservationKey, StoredObservation> _observations = [];
    private readonly Dictionary<AcceptanceKey, Accepted> _acceptances = [];

    public Task<WriteResult> AppendAsync(ProjectScopeKey scope, Observation observation, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        DemandScope(scope);
        Observation frozen = Freeze(observation);
        string json = JsonSerializer.Serialize(frozen);
        ObservationKey key = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId, frozen.SubscriptionId,
            frozen.CaptureId, frozen.ProjectionSha256);

        lock (_gate)
        {
            if (_observations.TryGetValue(key, out StoredObservation? existing))
            {
                return Task.FromResult(existing.Json == json ? WriteResult.Duplicate : WriteResult.Conflict);
            }

            _observations[key] = new StoredObservation(json, frozen);
            return Task.FromResult(WriteResult.Recorded);
        }
    }

    public Task<WriteResult> AcceptAsync(ProjectScopeKey scope, Guid designationId, Guid captureId,
        Guid subscriptionId, string projectionSha256, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        DemandScope(scope);

        if (designationId == Guid.Empty || captureId == Guid.Empty || subscriptionId == Guid.Empty ||
            !IsSha256(projectionSha256))
            throw new ArgumentException("A designation and its exact scoped observation projection are required.");

        ObservationKey observationKey = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId, subscriptionId,
            captureId, projectionSha256);
        AcceptanceKey acceptanceKey = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId, designationId);

        lock (_gate)
        {
            if (_acceptances.TryGetValue(acceptanceKey, out Accepted? existing))
            {
                bool sameBinding = existing.Observation.CaptureId == captureId &&
                    existing.Observation.SubscriptionId == subscriptionId &&
                    existing.Observation.ProjectionSha256 == projectionSha256;
                return Task.FromResult(sameBinding ? WriteResult.Duplicate : WriteResult.Conflict);
            }

            if (!_observations.TryGetValue(observationKey, out StoredObservation? stored) ||
                !stored.Observation.Complete)
            {
                return Task.FromResult(WriteResult.SourceUnavailable);
            }

            Accepted accepted = new(designationId, TimeProvider.System.GetUtcNow().UtcDateTime, stored.Observation);
            _acceptances[acceptanceKey] = accepted;
            return Task.FromResult(WriteResult.Recorded);
        }
    }

    public Task<Accepted?> ReadAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId, Guid designationId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        DemandScope(scope);

        if (subscriptionId == Guid.Empty || designationId == Guid.Empty)
            throw new ArgumentException("Subscription and designation are required.");

        AcceptanceKey key = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId, designationId);

        lock (_gate)
        {
            if (!_acceptances.TryGetValue(key, out Accepted? accepted) ||
                accepted.Observation.SubscriptionId != subscriptionId)
            {
                return Task.FromResult<Accepted?>(null);
            }

            return Task.FromResult<Accepted?>(accepted);
        }
    }

    public async Task<Guid?> AdoptAsync(ProjectScopeKey scope, Guid captureId, string projectionSha256, string actor,
        string? notes, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        DemandScope(scope);

        if (captureId == Guid.Empty || !IsSha256(projectionSha256) || string.IsNullOrWhiteSpace(actor) ||
            actor.Length > 256 || notes is { Length: > 2000 })
            throw new ArgumentException("An exact capture, projection and authenticated actor are required.");

        ObservationKey? observationKey = null;

        lock (_gate)
        {
            foreach ((ObservationKey key, StoredObservation stored) in _observations)
            {
                if (key.TenantId != scope.TenantId || key.WorkspaceId != scope.WorkspaceId ||
                    key.ProjectId != scope.ProjectId || key.CaptureId != captureId ||
                    key.ProjectionSha256 != projectionSha256 || !stored.Observation.Complete)
                {
                    continue;
                }

                observationKey = key;
                break;
            }
        }

        if (observationKey is null)
            return null;

        Guid designationId = Guid.NewGuid();
        WriteResult result = await AcceptAsync(
            scope,
            designationId,
            captureId,
            observationKey.Value.SubscriptionId,
            projectionSha256,
            ct).ConfigureAwait(false);

        return result is WriteResult.Recorded or WriteResult.Duplicate ? designationId : null;
    }

    public Task<Accepted?> ReadLatestAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId, DateTime asOfUtc,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        DemandScope(scope);

        if (subscriptionId == Guid.Empty || asOfUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("An exact subscription and UTC time are required.");

        lock (_gate)
        {
            Accepted? latest = null;
            Accepted? tied = null;

            foreach ((AcceptanceKey key, Accepted accepted) in _acceptances)
            {
                if (key.TenantId != scope.TenantId || key.WorkspaceId != scope.WorkspaceId ||
                    key.ProjectId != scope.ProjectId ||
                    accepted.Observation.SubscriptionId != subscriptionId || accepted.AcceptedUtc > asOfUtc)
                    continue;

                if (latest is null || accepted.AcceptedUtc > latest.AcceptedUtc)
                {
                    tied = null;
                    latest = accepted;
                    continue;
                }

                if (accepted.AcceptedUtc == latest.AcceptedUtc)
                    tied = accepted;
            }

            if (latest is null || tied is not null)
                return Task.FromResult<Accepted?>(null);

            return Task.FromResult<Accepted?>(latest);
        }
    }

    public Task<IReadOnlyList<Observation>> ListAsync(ProjectScopeKey scope, Guid subscriptionId, DateTime fromUtc,
        DateTime throughUtc, int limit, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        DemandScope(scope);

        if (subscriptionId == Guid.Empty || fromUtc.Kind != DateTimeKind.Utc ||
            throughUtc.Kind != DateTimeKind.Utc || fromUtc > throughUtc || limit is < 1 or > MaxObservations)
            throw new ArgumentException("A bounded, UTC observation window and subscription are required.");

        lock (_gate)
        {
            Observation[] rows = _observations
                .Where(pair =>
                    pair.Key.TenantId == scope.TenantId &&
                    pair.Key.WorkspaceId == scope.WorkspaceId &&
                    pair.Key.ProjectId == scope.ProjectId &&
                    pair.Key.SubscriptionId == subscriptionId &&
                    pair.Value.Observation.EffectiveUtc >= fromUtc &&
                    pair.Value.Observation.EffectiveUtc <= throughUtc)
                .Select(pair => pair.Value.Observation)
                .OrderByDescending(observation => observation.EffectiveUtc)
                .ThenBy(observation => observation.CaptureId)
                .ThenBy(observation => observation.ProjectionSha256, StringComparer.Ordinal)
                .Take(limit)
                .ToArray();
            return Task.FromResult<IReadOnlyList<Observation>>(rows);
        }
    }

    private void DemandScope(ProjectScopeKey scope)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        ArgumentNullException.ThrowIfNull(scope);
        ScopeContext active = scopes.GetCurrentScope();

        if (!scope.Matches(active.TenantId, active.WorkspaceId, active.ProjectId))
            throw new InvalidOperationException("The active project scope must match the posture ledger scope.");
    }

    private readonly record struct ObservationKey(
        Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid SubscriptionId, Guid CaptureId, string ProjectionSha256);

    private readonly record struct AcceptanceKey(
        Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid DesignationId);

    private sealed record StoredObservation(string Json, Observation Observation);
}
