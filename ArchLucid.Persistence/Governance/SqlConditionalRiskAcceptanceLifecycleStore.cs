using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Persistence.ApplicationPorts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;

using Dapper;

namespace ArchLucid.Persistence.Governance;

public sealed class SqlConditionalRiskAcceptanceLifecycleStore(ISqlConnectionFactory connections) : IConditionalRiskAcceptanceLifecycleStore
{
    public async Task<ConditionalRiskAcceptanceLifecycleSnapshot?> ReadSnapshotAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default)
    {
        DemandScope(scope);

        const string sql = """
            SELECT FindingId, OutcomeWire, FindingSuppressed, EvaluatedAtUtc, ApprovalRevision
            FROM dbo.RiskExceptionConditionalLifecycleSnapshots
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
              AND RiskExceptionId = @RiskExceptionId;
            """;

        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        SnapshotRow? row = await db.QuerySingleOrDefaultAsync<SnapshotRow>(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    scope.ProjectId,
                    RiskExceptionId = riskExceptionId,
                },
                cancellationToken: cancellationToken));

        if (row is null)
            return null;

        return new ConditionalRiskAcceptanceLifecycleSnapshot
        {
            RiskExceptionId = riskExceptionId,
            FindingId = row.FindingId,
            Outcome = ConditionalRiskAcceptanceLifecycleWireOutcomeCodec.FromWire(row.OutcomeWire),
            FindingSuppressed = row.FindingSuppressed,
            EvaluatedAtUtc = row.EvaluatedAtUtc,
            ApprovalRevision = row.ApprovalRevision,
        };
    }

    public async Task UpsertSnapshotAsync(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceLifecycleSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        DemandScope(scope);

        string outcomeWire = ConditionalRiskAcceptanceLifecycleWireOutcomeCodec.ToWire(snapshot.Outcome);

        const string sql = """
            MERGE dbo.RiskExceptionConditionalLifecycleSnapshots AS target
            USING (SELECT @TenantId TenantId, @WorkspaceId WorkspaceId, @ProjectId ProjectId, @RiskExceptionId RiskExceptionId) AS source
            ON target.TenantId = source.TenantId AND target.WorkspaceId = source.WorkspaceId
               AND target.ProjectId = source.ProjectId AND target.RiskExceptionId = source.RiskExceptionId
            WHEN MATCHED THEN
                UPDATE SET FindingId = @FindingId, OutcomeWire = @OutcomeWire, FindingSuppressed = @FindingSuppressed,
                           EvaluatedAtUtc = @EvaluatedAtUtc, ApprovalRevision = @ApprovalRevision
            WHEN NOT MATCHED THEN
                INSERT (TenantId, WorkspaceId, ProjectId, RiskExceptionId, FindingId, OutcomeWire, FindingSuppressed,
                        EvaluatedAtUtc, ApprovalRevision)
                VALUES (@TenantId, @WorkspaceId, @ProjectId, @RiskExceptionId, @FindingId, @OutcomeWire,
                        @FindingSuppressed, @EvaluatedAtUtc, @ApprovalRevision);
            """;

        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        await db.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    scope.ProjectId,
                    snapshot.RiskExceptionId,
                    snapshot.FindingId,
                    OutcomeWire = outcomeWire,
                    snapshot.FindingSuppressed,
                    snapshot.EvaluatedAtUtc,
                    snapshot.ApprovalRevision,
                },
                cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>> ListOpenEpisodesAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default)
    {
        DemandScope(scope);
        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> rows =
            await QueryEpisodesAsync(scope, riskExceptionId: null, openOnly: true, cancellationToken);
        return rows;
    }

    public async Task<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>> ListEpisodesForRiskExceptionAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default)
    {
        DemandScope(scope);
        return await QueryEpisodesAsync(scope, riskExceptionId, openOnly: false, cancellationToken);
    }

    public async Task ReplaceOpenEpisodesAsync(
        ProjectScopeKey scope,
        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> nextOpenEpisodes,
        IReadOnlyList<Guid> closedEpisodeIds,
        DateTimeOffset closedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(nextOpenEpisodes);
        ArgumentNullException.ThrowIfNull(closedEpisodeIds);
        DemandScope(scope);

        DateTimeOffset closedAt = closedAtUtc;
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        try
        {
            foreach (Guid episodeId in closedEpisodeIds)
            {
                const string closeSql = """
                    UPDATE dbo.RiskExceptionConditionalReconsiderationEpisodes
                    SET ClosedAtUtc = @ClosedAtUtc
                    WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
                      AND EpisodeId = @EpisodeId AND ClosedAtUtc IS NULL;
                    """;

                await db.ExecuteAsync(
                    new CommandDefinition(
                        closeSql,
                        new
                        {
                            scope.TenantId,
                            scope.WorkspaceId,
                            scope.ProjectId,
                            EpisodeId = episodeId,
                            ClosedAtUtc = closedAt,
                        },
                        transaction: tx,
                        cancellationToken: cancellationToken));
            }

            foreach (ConditionalRiskAcceptanceReconsiderationEpisode episode in nextOpenEpisodes)
            {
                const string upsertSql = """
                    IF NOT EXISTS (
                        SELECT 1 FROM dbo.RiskExceptionConditionalReconsiderationEpisodes
                        WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
                          AND EpisodeId = @EpisodeId)
                    INSERT dbo.RiskExceptionConditionalReconsiderationEpisodes
                        (TenantId, WorkspaceId, ProjectId, EpisodeId, RiskExceptionId, FindingId,
                         OpenedAtUtc, ClosedAtUtc, EscalatedAtUtc, NoticeObligation)
                    VALUES (@TenantId, @WorkspaceId, @ProjectId, @EpisodeId, @RiskExceptionId, @FindingId,
                            @OpenedAtUtc, NULL, @EscalatedAtUtc, @NoticeObligation);
                    ELSE
                    UPDATE dbo.RiskExceptionConditionalReconsiderationEpisodes
                    SET EscalatedAtUtc = @EscalatedAtUtc, NoticeObligation = @NoticeObligation
                    WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
                      AND EpisodeId = @EpisodeId AND ClosedAtUtc IS NULL;
                    """;

                await db.ExecuteAsync(
                    new CommandDefinition(
                        upsertSql,
                        new
                        {
                            scope.TenantId,
                            scope.WorkspaceId,
                            scope.ProjectId,
                            episode.EpisodeId,
                            episode.RiskExceptionId,
                            episode.FindingId,
                            episode.OpenedAtUtc,
                            episode.EscalatedAtUtc,
                            NoticeObligation = (byte)episode.NoticeObligation,
                        },
                        transaction: tx,
                        cancellationToken: cancellationToken));
            }

            await tx.CommitAsync(cancellationToken);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task<IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode>> QueryEpisodesAsync(
        ProjectScopeKey scope,
        Guid? riskExceptionId,
        bool openOnly,
        CancellationToken cancellationToken)
    {
        string sql = """
            SELECT EpisodeId, RiskExceptionId, FindingId, OpenedAtUtc, ClosedAtUtc, EscalatedAtUtc, NoticeObligation
            FROM dbo.RiskExceptionConditionalReconsiderationEpisodes
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
            """;

        if (riskExceptionId is Guid id)
            sql += " AND RiskExceptionId = @RiskExceptionId";

        if (openOnly)
            sql += " AND ClosedAtUtc IS NULL";

        sql += " ORDER BY OpenedAtUtc, EpisodeId;";

        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        IEnumerable<EpisodeRow> rows = await db.QueryAsync<EpisodeRow>(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    scope.ProjectId,
                    RiskExceptionId = riskExceptionId,
                },
                cancellationToken: cancellationToken));

        return rows.Select(MapEpisode).ToArray();
    }

    private static ConditionalRiskAcceptanceReconsiderationEpisode MapEpisode(EpisodeRow row) =>
        new()
        {
            EpisodeId = row.EpisodeId,
            RiskExceptionId = row.RiskExceptionId,
            FindingId = row.FindingId,
            OpenedAtUtc = row.OpenedAtUtc,
            ClosedAtUtc = row.ClosedAtUtc,
            EscalatedAtUtc = row.EscalatedAtUtc,
            NoticeObligation = (ConditionalRiskAcceptanceNoticeObligationState)row.NoticeObligation,
        };

    private static void DemandScope(ProjectScopeKey scope)
    {
        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
            throw new ArgumentException("Project scope must include tenant, workspace, and project.", nameof(scope));
    }

    private sealed record SnapshotRow(
        string FindingId,
        string OutcomeWire,
        bool FindingSuppressed,
        DateTimeOffset EvaluatedAtUtc,
        int? ApprovalRevision);

    private sealed record EpisodeRow(
        Guid EpisodeId,
        Guid RiskExceptionId,
        string FindingId,
        DateTimeOffset OpenedAtUtc,
        DateTimeOffset? ClosedAtUtc,
        DateTimeOffset? EscalatedAtUtc,
        byte NoticeObligation);
}