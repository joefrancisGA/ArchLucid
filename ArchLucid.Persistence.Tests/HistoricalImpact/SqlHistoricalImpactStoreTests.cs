using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.HistoricalImpact;

using Dapper;

using Microsoft.Data.SqlClient;

using Moq;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Persistence.Tests.HistoricalImpact;

[Trait("Category", "Integration")]
[Collection(nameof(SqlServerPersistenceCollection))]
public sealed class SqlHistoricalImpactStoreTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Retained_reverse_lookup_is_idempotent_scoped_keyset_paged_and_removed_with_its_source()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        var key = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var other = ProjectScopeKey.Create(key.TenantId, key.WorkspaceId, Guid.NewGuid());
        ScopeContext authorized = ToScope(key);
        Mock<IScopeContextProvider> binding = new();
        binding.Setup(provider => provider.GetCurrentScope()).Returns(() => authorized);
        var connections = new SqlConnectionFactory(fixture.ConnectionString);
        var store = new SqlHistoricalImpactStore(connections, binding.Object);
        await using SqlConnection db = await connections.CreateOpenConnectionAsync(CancellationToken.None);
        Guid affected = Guid.NewGuid();
        Guid otherComponent = Guid.NewGuid();
        Guid unknown = Guid.NewGuid();
        Guid foreign = Guid.NewGuid();
        string hash = new('A', 64);
        var defect = new Defect(ComponentKind.Component, "shared", ["2"], []);
        await SeedAsync(key, affected);
        await SeedAsync(key, otherComponent);
        await SeedAsync(key, unknown);
        await SeedAsync(other, foreign);
        Source source = Projection(affected, "shared");

        var outcomes = await Task.WhenAll(
            store.AppendAsync(key, source, CancellationToken.None),
            store.AppendAsync(key, source, CancellationToken.None));
        Assert.Contains(WriteResult.Created, outcomes);
        Assert.Contains(WriteResult.AlreadyCurrent, outcomes);
        Assert.Equal(WriteResult.Conflict,
            await store.AppendAsync(key, Projection(affected, "new"), CancellationToken.None));
        Assert.Equal(WriteResult.Created,
            await store.AppendAsync(key, Projection(otherComponent, "different"), CancellationToken.None));
        Assert.Equal(WriteResult.SourceUnavailable,
            await store.AppendAsync(key, Projection(foreign, "shared"), CancellationToken.None));

        Page page = await store.ReadAsync(key, Product.SecureNow, defect, null, 1, CancellationToken.None);
        Assert.NotNull(page.NextAfterSourceId);
        Page next = await store.ReadAsync(key, Product.SecureNow, defect, page.NextAfterSourceId, 1, CancellationToken.None);
        Assert.Null(next.NextAfterSourceId);
        RetainedSource[] candidates = [.. page.Sources, .. next.Sources];
        Assert.NotNull(Assert.Single(candidates, row => row.SourceId == affected).Projection);
        Assert.Null(Assert.Single(candidates, row => row.SourceId == unknown).Projection);
        Assert.Equal(3, (await store.ReadAsync(key, Product.SecureNow, null, null, 16, CancellationToken.None)).Sources.Count);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.ReadAsync(other, Product.SecureNow, defect, null, 16, CancellationToken.None));

        authorized = ToScope(other);
        Assert.Equal(foreign,
            Assert.Single((await store.ReadAsync(other, Product.SecureNow, defect, null, 16, CancellationToken.None)).Sources).SourceId);

        authorized = ToScope(key);
        await db.ExecuteAsync("UPDATE dbo.HistoricalImpactSources SET ProjectionJson = N'{}' WHERE SourceId = @affected;", new { affected });
        var changed = await store.ReadAsync(key, Product.SecureNow, defect, null, 16, CancellationToken.None);
        Assert.Null(Assert.Single(changed.Sources, row => row.SourceId == affected).Projection);
        await db.ExecuteAsync("DELETE FROM dbo.AzureInventorySnapshots WHERE SnapshotId = @affected;", new { affected });
        Assert.Equal(0, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.HistoricalImpactComponents WHERE SourceId = @affected;", new { affected }));
        Assert.Equal(unknown,
            Assert.Single((await store.ReadAsync(key, Product.SecureNow, defect, null, 16, CancellationToken.None)).Sources).SourceId);

        Source Projection(Guid id, string component) => new(id, Product.SecureNow, hash,
        [
            new("stage", RecordKind.StageOutput, true, [new(ComponentKind.Component, component, "2", hash, true)], [])
        ]);

        Task SeedAsync(ProjectScopeKey scope, Guid id) => db.ExecuteAsync("""
            INSERT dbo.AzureExtractorPackages
                (PackageId, TenantId, WorkspaceId, ProjectId, RunId, CreatedUtc, SchemaVersion,
                 OriginalFileName, ManifestJson, PackageBytes)
            VALUES (@PackageId, @TenantId, @WorkspaceId, @ProjectId, NULL, SYSUTCDATETIME(), 1,
                N'fnd107.zip', N'{}', 0x00);

            INSERT dbo.AzureInventorySnapshots
                (SnapshotId, TenantId, WorkspaceId, ProjectId, PackageId, CaptureStatus, CapturedUtc, CreatedUtc, UpdatedUtc)
            VALUES (@Id, @TenantId, @WorkspaceId, @ProjectId, @PackageId, 1,
                SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME());
            """, new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, Id = id, PackageId = Guid.NewGuid() });
    }

    private static ScopeContext ToScope(ProjectScopeKey key) =>
        new() { TenantId = key.TenantId, WorkspaceId = key.WorkspaceId, ProjectId = key.ProjectId };
}
