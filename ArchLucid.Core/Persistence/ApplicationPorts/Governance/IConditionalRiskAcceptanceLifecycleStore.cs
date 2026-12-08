using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.Persistence.ApplicationPorts.Governance;

public interface IConditionalRiskAcceptanceLifecycleStore
{
    Task<ConditionalRiskAcceptanceLifecycleSnapshot?> ReadSnapshotAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default);

    Task UpsertSnapshotAsync(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceLifecycleSnapshot snapshot,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>> ListOpenEpisodesAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>> ListEpisodesForRiskExceptionAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default);

    Task ReplaceOpenEpisodesAsync(
        ProjectScopeKey scope,
        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> nextOpenEpisodes,
        IReadOnlyList<Guid> closedEpisodeIds,
        DateTimeOffset closedAtUtc,
        CancellationToken cancellationToken = default);
}