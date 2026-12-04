using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.AzureExtractor;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class SqlPostureObservationLedgerTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Parallel_replay_conflicts_and_later_adoption_preserve_the_scoped_history()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        SqlConnectionFactory db = new(fixture.ConnectionString);
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ScopeContext context = new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId };
        var ledger = new SqlPostureObservationLedger(db, new FixedTestScopeContextProvider(context));
        Guid subscription = Guid.NewGuid();
        DateTime first = new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc).AddTicks(1234);
        Observation clean = await SeedAsync(db, scope, subscription, first);
        first = clean.EffectiveUtc;
        Observation changed = (await SeedAsync(db, scope, subscription, first.AddDays(1))) with
        {
            Exposures = [new(Guid.NewGuid(), [Guid.NewGuid()])],
        };
        Guid initial = await DesignateAsync(db, scope, clean);
        Guid next = await DesignateAsync(db, scope, changed);
        Assert.Equal(WriteResult.SourceUnavailable, await AcceptAsync(initial, clean));
        Assert.Equal(WriteResult.Recorded, await ledger.AppendAsync(scope, clean, default));
        var deliveries = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ledger.AppendAsync(scope, changed, default)));
        Assert.Single(deliveries, item => item == WriteResult.Recorded);
        Assert.Equal(3, deliveries.Count(item => item == WriteResult.Duplicate));
        Assert.Equal(WriteResult.Conflict, await ledger.AppendAsync(scope, changed with { Exposures = [] }, default));
        Assert.Equal(WriteResult.Recorded, await AcceptAsync(initial, clean));
        Assert.Equal(WriteResult.Recorded, await AcceptAsync(next, changed));
        Assert.Equal(WriteResult.Duplicate, await AcceptAsync(next, changed));
        Assert.Equal(WriteResult.Conflict, await AcceptAsync(initial, changed));

        var earlier = Assert.IsType<Accepted>(await ledger.ReadAcceptanceAsync(scope, subscription, initial, default));
        var later = Assert.IsType<Accepted>(await ledger.ReadAcceptanceAsync(scope, subscription, next, default));
        Assert.Empty(earlier.Observation.Exposures);
        Assert.Single(later.Observation.Exposures);
        var history = await ledger.ListAsync(scope, subscription, first, first.AddDays(2), 10, default);
        Assert.Equal(new[] { changed.CaptureId, clean.CaptureId }, history.Select(item => item.CaptureId));
        Assert.Equal(WriteResult.SourceUnavailable, await ledger.AppendAsync(scope,
            changed with { SubscriptionId = Guid.NewGuid() }, default));
        Assert.Null(await ledger.ReadAcceptanceAsync(scope, Guid.NewGuid(), initial, default));
        ProjectScopeKey foreign = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => ledger.ListAsync(foreign, subscription, first, first.AddDays(2), 10, default));

        Task<WriteResult> AcceptAsync(Guid designation, Observation observation) =>
            ledger.AcceptAsync(scope, designation, observation.CaptureId, subscription, observation.ProjectionSha256, default);
    }

    private static async Task<Observation> SeedAsync(SqlConnectionFactory factory, ProjectScopeKey scope,
        Guid subscription, DateTime captured)
    {
        Guid package = Guid.NewGuid();
        Guid snapshot = Guid.NewGuid();
        await new SqlAzureExtractorPackageRepository(factory).InsertAsync(new AzureExtractorPackageRecord
        {
            PackageId = package, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            CreatedUtc = captured, SchemaVersion = 1, OriginalFileName = "inventory.zip", ManifestJson = "{}",
            PackageBytes = [0x50, 0x4B],
        }, default);
        await new SqlAzureInventorySnapshotRepository(factory).InsertHeaderAsync(new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshot, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            PackageId = package, SubscriptionId = subscription.ToString("D"), CapturedUtc = captured,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CreatedUtc = captured, UpdatedUtc = captured,
        }, default);
        // Bind to the time actually represented by the database's inventory header.
        var context = new ScopeContext { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId };
        var header = await new SqlAzureInventorySnapshotRepository(factory).TryGetBySnapshotIdAsync(context, snapshot, default);
        return new(snapshot, subscription, DateTime.SpecifyKind(header!.CapturedUtc!.Value, DateTimeKind.Utc),
            new string('A', 64), new string('B', 64), true, []);
    }

    private static async Task<Guid> DesignateAsync(SqlConnectionFactory factory, ProjectScopeKey scope, Observation observation)
    {
        Guid id = Guid.NewGuid();
        await new SqlAzureInventoryBaselineRepository(factory).InsertAsync(new AzureInventoryBaselineRecord
        {
            BaselineId = id, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            SnapshotId = observation.CaptureId, BaselineKind = AzureInventoryBaselineKind.Security,
            SubscriptionId = observation.SubscriptionId.ToString("D"), DesignatedBy = "test-operator",
            DesignatedUtc = observation.EffectiveUtc.AddMinutes(1),
        }, default);
        return id;
    }
}
