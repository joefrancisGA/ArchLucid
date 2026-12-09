using System.Text.RegularExpressions;

using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Governance;
using ArchLucid.TestSupport;

using Dapper;

using FluentAssertions;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Sql;

/// <summary>
/// FND-138/FND-139 SQL integration: migration 458 lifecycle snapshots and reconsideration episodes.
/// </summary>
[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
[Trait("Category", "Integration")]
[Trait("Suite", "Fnd138")]
public sealed class SqlFnd138139LifecycleStoreTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Lifecycle_snapshot_and_episodes_round_trip_on_sql()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();
        const string findingId = "finding-a";
        DateTimeOffset evaluatedAt = DateTimeOffset.Parse("2026-01-15T12:00:00+00:00");
        DateTimeOffset openedAt = evaluatedAt.AddMinutes(-5);
        DateTimeOffset closedAt = evaluatedAt.AddMinutes(10);

        await using SqlConnection connection = new(fixture.ConnectionString);
        await connection.OpenAsync();

        await connection.ExecuteAsync(
            """
            INSERT INTO dbo.RiskExceptions
              (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId, OwnerUserId, CreatedByUserId,
               CreatedAtUtc, ExpiresAtUtc, EvidenceRef, Rationale, Status)
            VALUES
              (@RiskExceptionId, @TenantId, @WorkspaceId, @ProjectId, @FindingId, @Owner, @Owner,
               SYSUTCDATETIME(), DATEADD(day, 7, SYSUTCDATETIME()), @Evidence, @Rationale, 1);
            """,
            new
            {
                RiskExceptionId = riskExceptionId,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                FindingId = findingId,
                Owner = "owner",
                Evidence = "evidence://1",
                Rationale = "rationale",
            });

        await ReplayMigration(connection, "458_RiskExceptionConditionalLifecycle.sql");

        TestSqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlConditionalRiskAcceptanceLifecycleStore store = new(factory);

        ConditionalRiskAcceptanceLifecycleSnapshot snapshot = new()
        {
            RiskExceptionId = riskExceptionId,
            FindingId = findingId,
            Outcome = ConditionalRiskAcceptanceLifecycleWireOutcome.EvidenceInsufficient,
            FindingSuppressed = false,
            EvaluatedAtUtc = evaluatedAt,
            ApprovalRevision = 2,
        };

        await store.UpsertSnapshotAsync(scope, snapshot);

        Guid episodeId = Guid.NewGuid();
        ConditionalRiskAcceptanceReconsiderationEpisode openEpisode = new()
        {
            EpisodeId = episodeId,
            RiskExceptionId = riskExceptionId,
            FindingId = findingId,
            OpenedAtUtc = openedAt,
            EscalatedAtUtc = null,
            NoticeObligation = ConditionalRiskAcceptanceNoticeObligationState.IntentRecorded,
        };

        await store.ReplaceOpenEpisodesAsync(scope, [openEpisode], [], closedAt, CancellationToken.None);

        ConditionalRiskAcceptanceLifecycleSnapshot? readSnapshot =
            await store.ReadSnapshotAsync(scope, riskExceptionId);

        readSnapshot.Should().NotBeNull();
        readSnapshot!.Outcome.Should().Be(ConditionalRiskAcceptanceLifecycleWireOutcome.EvidenceInsufficient);
        readSnapshot.FindingSuppressed.Should().BeFalse();
        readSnapshot.ApprovalRevision.Should().Be(2);

        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> openEpisodes =
            await store.ListOpenEpisodesAsync(scope);

        openEpisodes.Should().ContainSingle();
        openEpisodes[0].EpisodeId.Should().Be(episodeId);
        openEpisodes[0].NoticeObligation.Should().Be(ConditionalRiskAcceptanceNoticeObligationState.IntentRecorded);

        await store.ReplaceOpenEpisodesAsync(scope, [], [episodeId], closedAt, CancellationToken.None);

        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> afterClose =
            await store.ListOpenEpisodesAsync(scope);

        afterClose.Should().BeEmpty();

        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> history =
            await store.ListEpisodesForRiskExceptionAsync(scope, riskExceptionId);

        history.Should().ContainSingle();
        history[0].ClosedAtUtc.Should().Be(closedAt);
    }

    private static async Task ReplayMigration(SqlConnection connection, string migration)
    {
        System.Reflection.Assembly assembly = typeof(SqlRiskExceptionRepository).Assembly;
        string name = assembly.GetManifestResourceNames().Single(value =>
            value.EndsWith("." + migration, StringComparison.Ordinal));
        using StreamReader reader = new(assembly.GetManifestResourceStream(name)!);

        foreach (string batch in Regex.Split(await reader.ReadToEndAsync(), @"(?im)^[ \t]*GO[ \t]*\r?$"))
        {
            if (!string.IsNullOrWhiteSpace(batch))
                await connection.ExecuteAsync(batch);
        }
    }
}