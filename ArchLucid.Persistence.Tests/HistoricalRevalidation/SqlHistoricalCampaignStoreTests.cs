using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.HistoricalRevalidation;
using ArchLucid.Persistence.Transactions;

using Moq;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;
using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Persistence.Tests.HistoricalRevalidation;

[Trait("Category", "Integration")]
[Collection(nameof(SqlServerPersistenceCollection))]
public sealed class SqlHistoricalCampaignStoreTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Campaign_and_outcome_are_transactional_idempotent_and_exactly_project_scoped()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var foreign = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid());
        ScopeContext current = new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId };
        var scopes = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(() => current);
        SqlConnectionFactory connections = new(fixture.ConnectionString);
        var store = new SqlHistoricalCampaignStore(connections, scopes.Object);
        var now = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);
        var defect = new ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign.Defect(
            Guid.NewGuid(), new(ComponentKind.Component, "shared", ["v1"], []), Severity.Critical, "v2", new string('a', 64));
        var request = new Request(Guid.NewGuid(), defect.Id, now.AddHours(2), 2, 16);
        var item = new Item(Guid.NewGuid(), Product.Authority, Guid.NewGuid(), ImpactState.UnknownLineage, new(false, true, null), [], [], false);
        var plan = new Plan(request, defect, "operator", now, [item], false, false);
        var result = new Result(item.Id, Disposition.LineageUnresolved, "lineage_missing", now);

        Assert.Equal(new[] { Admission.Created, Admission.Existing },
            (await Task.WhenAll(AdmitAsync(plan), AdmitAsync(plan with { AdmittedUtc = now.AddSeconds(1) }))).Order().ToArray());
        Assert.Equal(Admission.Conflict, await AdmitAsync(plan with { Request = request with { ItemLimit = 1 } }));

        await using var db = await connections.CreateOpenConnectionAsync(CancellationToken.None);
        await using (var work = new DapperArchLucidUnitOfWork(db, db.BeginTransaction()))
        {
            Assert.False(await store.AppendAsync(scope, request.Id, result with { ItemId = Guid.NewGuid() }, work, CancellationToken.None));
            Assert.True(await store.AppendAsync(scope, request.Id, result, work, CancellationToken.None));
            await work.RollbackAsync(CancellationToken.None);
        }

        Assert.Empty(await store.ReadResultsAsync(scope, request.Id, CancellationToken.None));
        await using var writeDb = await connections.CreateOpenConnectionAsync(CancellationToken.None);
        await using (var work = new DapperArchLucidUnitOfWork(writeDb, writeDb.BeginTransaction()))
        {
            Assert.True(await store.AppendAsync(scope, request.Id, result, work, CancellationToken.None));
            Assert.False(await store.AppendAsync(scope, request.Id, result, work, CancellationToken.None));
            await work.CommitAsync(CancellationToken.None);
        }

        Assert.Equal(result, Assert.Single(await store.ReadResultsAsync(scope, request.Id, CancellationToken.None)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => store.ReadAsync(foreign, request.Id, CancellationToken.None));
        current = new() { TenantId = foreign.TenantId, WorkspaceId = foreign.WorkspaceId, ProjectId = foreign.ProjectId };
        Assert.Null(await store.ReadAsync(foreign, request.Id, CancellationToken.None));
        Assert.Empty(await store.ReadResultsAsync(foreign, request.Id, CancellationToken.None));

        async Task<Admission> AdmitAsync(Plan input)
        {
            await using var connection = await connections.CreateOpenConnectionAsync(CancellationToken.None);
            await using var work = new DapperArchLucidUnitOfWork(connection, connection.BeginTransaction());
            var admitted = await store.AdmitAsync(scope, input, work, CancellationToken.None);
            await work.CommitAsync(CancellationToken.None);
            return admitted;
        }
    }
}
