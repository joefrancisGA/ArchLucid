namespace ArchLucid.Core.Governance.ConditionalRiskAcceptance;

/// <summary>Durable FND-139 reconsideration episode. Does not send customer notices.</summary>
public sealed class ConditionalRiskAcceptanceReconsiderationEpisode
{
    public required Guid EpisodeId
    {
        get;
        init;
    }

    public required Guid RiskExceptionId
    {
        get;
        init;
    }

    public required string FindingId
    {
        get;
        init;
    }

    public required DateTimeOffset OpenedAtUtc
    {
        get;
        init;
    }

    public DateTimeOffset? ClosedAtUtc
    {
        get;
        init;
    }

    public DateTimeOffset? EscalatedAtUtc
    {
        get;
        init;
    }

    public required ConditionalRiskAcceptanceNoticeObligationState NoticeObligation
    {
        get;
        init;
    }
}