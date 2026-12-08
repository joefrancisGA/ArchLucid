using ArchLucid.Core.Governance.ConditionalRiskAcceptance;

namespace ArchLucid.Application.Governance;

/// <summary>Read-side FND-138/139 lifecycle view for API, UI, and export.</summary>
public static class ConditionalRiskAcceptanceLifecycleProjection
{
    public sealed record EpisodeView(
        Guid EpisodeId,
        DateTimeOffset OpenedAtUtc,
        DateTimeOffset? ClosedAtUtc,
        DateTimeOffset? EscalatedAtUtc,
        ConditionalRiskAcceptanceNoticeObligationState NoticeObligation);

    public sealed record View(
        Guid RiskExceptionId,
        string FindingId,
        ConditionalRiskAcceptanceLifecycleWireOutcome? Outcome,
        bool FindingSuppressed,
        DateTimeOffset? EvaluatedAtUtc,
        int? ApprovalRevision,
        IReadOnlyList<EpisodeView> Episodes);

    public static View Project(
        Guid riskExceptionId,
        string findingId,
        ConditionalRiskAcceptanceLifecycleSnapshot? snapshot,
        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> episodes)
    {
        ArgumentNullException.ThrowIfNull(episodes);

        List<EpisodeView> episodeViews = episodes
            .OrderBy(episode => episode.OpenedAtUtc)
            .ThenBy(episode => episode.EpisodeId)
            .Select(episode => new EpisodeView(
                episode.EpisodeId,
                episode.OpenedAtUtc,
                episode.ClosedAtUtc,
                episode.EscalatedAtUtc,
                episode.NoticeObligation))
            .ToList();

        if (snapshot is null)
        {
            return new View(
                riskExceptionId,
                findingId,
                null,
                false,
                null,
                null,
                episodeViews);
        }

        return new View(
            riskExceptionId,
            findingId,
            snapshot.Outcome,
            snapshot.FindingSuppressed,
            snapshot.EvaluatedAtUtc,
            snapshot.ApprovalRevision,
            episodeViews);
    }
}