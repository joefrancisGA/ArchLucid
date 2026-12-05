using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.HistoricalRevalidation;
using ArchLucid.Persistence.Transactions;

using Moq;

namespace ArchLucid.Persistence.Tests.HistoricalRevalidation;

[Trait("Category", "Integration")]
[Collection(nameof(SqlServerPersistenceCollection))]
public sealed class SqlAssessmentCorrectionSupersessionStoreTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Supersession_rows_are_append_only_idempotent_and_scope_isolated()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ProjectScopeKey foreign = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid());
        ScopeContext current = new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId };
        var scopes = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(() => current);
        SqlConnectionFactory connections = new(fixture.ConnectionString);
        var store = new SqlAssessmentCorrectionSupersessionStore(connections, scopes.Object);
        var now = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        Guid original = Guid.NewGuid();
        AssessmentCorrectionSupersession row = CreateRow(original, now);

        await using var writeDb = await connections.CreateOpenConnectionAsync(CancellationToken.None);
        await using (var work = new DapperArchLucidUnitOfWork(writeDb, writeDb.BeginTransaction()))
        {
            Assert.Equal(AssessmentCorrectionSupersessionAppendOutcome.Created,
                await store.AppendAsync(scope, row, work, CancellationToken.None));
            Assert.Equal(AssessmentCorrectionSupersessionAppendOutcome.Existing,
                await store.AppendAsync(scope, row, work, CancellationToken.None));
            await work.CommitAsync(CancellationToken.None);
        }

        AssessmentCorrectionSupersession conflict = CreateRow(original, now, supersessionId: row.SupersessionId);
        await using var conflictDb = await connections.CreateOpenConnectionAsync(CancellationToken.None);
        await using (var work = new DapperArchLucidUnitOfWork(conflictDb, conflictDb.BeginTransaction()))
        {
            Assert.Equal(AssessmentCorrectionSupersessionAppendOutcome.Conflict,
                await store.AppendAsync(scope, conflict, work, CancellationToken.None));
            await work.RollbackAsync(CancellationToken.None);
        }

        IReadOnlyList<AssessmentCorrectionSupersession> history =
            await store.ReadForOriginalAssessmentAsync(scope, original, CancellationToken.None);
        Assert.Equal(row.SupersessionId, Assert.Single(history).SupersessionId);

        current = new() { TenantId = foreign.TenantId, WorkspaceId = foreign.WorkspaceId, ProjectId = foreign.ProjectId };
        Assert.Empty(await store.ReadForOriginalAssessmentAsync(foreign, original, CancellationToken.None));
    }

    private static AssessmentCorrectionSupersession CreateRow(
        Guid original,
        DateTimeOffset recorded,
        Guid? supersessionId = null) => new()
    {
        SupersessionId = supersessionId ?? Guid.NewGuid(),
        OriginalAssessmentId = original,
        CorrectedAssessmentId = Guid.NewGuid(),
        OriginalDescriptorSha256 = new string('a', 64),
        CorrectedOutputSha256 = new string('b', 64),
        ActorPrincipalId = "operator",
        InvestigationState = AssessmentCorrectionInvestigationState.InvestigationPending,
        RecordedAtUtc = recorded,
    };
}
