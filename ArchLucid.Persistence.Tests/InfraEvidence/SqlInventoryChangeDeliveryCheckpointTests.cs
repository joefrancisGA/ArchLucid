using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Tests.Support;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class SqlInventoryChangeDeliveryCheckpointTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Scoped_streams_remain_isolated_and_allocate_ordinals_per_subscription()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        InventoryChangeDeliveryStreamKey streamA =
            InventoryChangeDeliveryStreamKey.FromScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId, "sub-a");
        InventoryChangeDeliveryStreamKey streamB =
            InventoryChangeDeliveryStreamKey.FromScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId, "sub-b");
        SqlScopedInventoryChangeDeliveryCheckpoint checkpoint =
            new(new SqlConnectionFactory(fixture.ConnectionString));

        await checkpoint.ApplyAsync(streamA, [Observation(1, "obs-a-1")], CancellationToken.None);
        await checkpoint.ApplyAsync(streamB, [Observation(1, "obs-b-1")], CancellationToken.None);
        InventoryChangeDeliveryCheckpointApplyResult secondOnA =
            await checkpoint.ApplyAsync(streamA, [Observation(2, "obs-a-2")], CancellationToken.None);

        Assert.Equal(["obs-a-2"], secondOnA.AppliedObservationIds);

        await using SqlConnection connection = new(fixture.ConnectionString);
        await connection.OpenAsync();
        int rowCount = await connection.ExecuteScalarAsync<int>(
            """
            SELECT COUNT(*) FROM dbo.InventoryChangeDeliveryCheckpointApplied
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId;
            """,
            scope);

        Assert.Equal(3, rowCount);
    }

  [SkippableFact]
    public async Task Duplicate_snapshot_delivery_is_idempotent_on_sql()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        InventoryChangeDeliveryStreamKey stream = InventoryChangeDeliveryStreamKey.FromScope(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "sub");
        SqlScopedInventoryChangeDeliveryCheckpoint checkpoint =
            new(new SqlConnectionFactory(fixture.ConnectionString));
        InventoryChangeDeliveryObservation observation = Observation(1, "snap-1", new { observed = 1 });

        await checkpoint.ApplyAsync(stream, [observation], CancellationToken.None);
        InventoryChangeDeliveryCheckpointApplyResult replay =
            await checkpoint.ApplyAsync(stream, [observation], CancellationToken.None);

        Assert.Empty(replay.AppliedObservationIds);
        Assert.Equal(1, replay.Checkpoint);
    }

    private static InventoryChangeDeliveryObservation Observation(int ordinal, string id, object change = null!)
    {
        JsonElement payload = change is null
            ? JsonSerializer.SerializeToElement(new { placeholder = true })
            : JsonSerializer.SerializeToElement(change);

        return new(ordinal, id, payload);
    }
}