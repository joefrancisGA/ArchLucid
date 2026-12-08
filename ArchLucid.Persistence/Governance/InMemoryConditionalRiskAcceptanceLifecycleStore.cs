using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Persistence.ApplicationPorts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Governance;

public sealed class InMemoryConditionalRiskAcceptanceLifecycleStore : IConditionalRiskAcceptanceLifecycleStore
{
    private readonly object _gate = new();
    private readonly Dictionary<SnapshotKey, ConditionalRiskAcceptanceLifecycleSnapshot> _snapshots = new();
    private readonly Dictionary<EpisodeKey, ConditionalRiskAcceptanceReconsiderationEpisode> _episodes = new();

    public Task<ConditionalRiskAcceptanceLifecycleSnapshot?> ReadSnapshotAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default)
    {
        DemandScope(scope);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _snapshots.TryGetValue(new SnapshotKey(scope, riskExceptionId), out ConditionalRiskAcceptanceLifecycleSnapshot? snapshot);
            return Task.FromResult(snapshot);
        }
    }

    public Task UpsertSnapshotAsync(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceLifecycleSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        DemandScope(scope);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _snapshots[new SnapshotKey(scope, snapshot.RiskExceptionId)] = snapshot;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>> ListOpenEpisodesAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default)
    {
        DemandScope(scope);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            List<ConditionalRiskAcceptanceReconsiderationEpisode> rows = _episodes
                .Where(pair => pair.Key.Scope.Equals(scope) && pair.Value.ClosedAtUtc is null)
                .Select(pair => pair.Value)
                .OrderBy(row => row.OpenedAtUtc)
                .ThenBy(row => row.EpisodeId)
                .ToList();

            return Task.FromResult<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>>(rows);
        }
    }

    public Task<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>> ListEpisodesForRiskExceptionAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default)
    {
        DemandScope(scope);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            List<ConditionalRiskAcceptanceReconsiderationEpisode> rows = _episodes
                .Where(pair => pair.Key.Scope.Equals(scope) && pair.Value.RiskExceptionId == riskExceptionId)
                .Select(pair => pair.Value)
                .OrderBy(row => row.OpenedAtUtc)
                .ThenBy(row => row.EpisodeId)
                .ToList();

            return Task.FromResult<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>>(rows);
        }
    }

    public Task ReplaceOpenEpisodesAsync(
        ProjectScopeKey scope,
        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> nextOpenEpisodes,
        IReadOnlyList<Guid> closedEpisodeIds,
        DateTimeOffset closedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(nextOpenEpisodes);
        ArgumentNullException.ThrowIfNull(closedEpisodeIds);
        DemandScope(scope);
        cancellationToken.ThrowIfCancellationRequested();

        DateTimeOffset closedAt = closedAtUtc;
        HashSet<Guid> closed = new(closedEpisodeIds);

        lock (_gate)
        {
            foreach (Guid episodeId in closed)
            {
                EpisodeKey key = new(scope, episodeId);

                if (!_episodes.TryGetValue(key, out ConditionalRiskAcceptanceReconsiderationEpisode? existing))
                    continue;

                if (existing.ClosedAtUtc is not null)
                    continue;

                _episodes[key] = new ConditionalRiskAcceptanceReconsiderationEpisode
                {
                    EpisodeId = existing.EpisodeId,
                    RiskExceptionId = existing.RiskExceptionId,
                    FindingId = existing.FindingId,
                    OpenedAtUtc = existing.OpenedAtUtc,
                    ClosedAtUtc = closedAt,
                    EscalatedAtUtc = existing.EscalatedAtUtc,
                    NoticeObligation = existing.NoticeObligation,
                };
            }

            foreach (ConditionalRiskAcceptanceReconsiderationEpisode episode in nextOpenEpisodes)
            {
                _episodes[new EpisodeKey(scope, episode.EpisodeId)] = episode;
            }
        }

        return Task.CompletedTask;
    }

    private static void DemandScope(ProjectScopeKey scope)
    {
        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
            throw new ArgumentException("Project scope must include tenant, workspace, and project.", nameof(scope));
    }

    private readonly record struct SnapshotKey(ProjectScopeKey Scope, Guid RiskExceptionId);

    private readonly record struct EpisodeKey(ProjectScopeKey Scope, Guid EpisodeId);
}