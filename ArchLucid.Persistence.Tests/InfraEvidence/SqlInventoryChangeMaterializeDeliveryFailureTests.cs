using System.Security.Cryptography;
using System.Text;

using ArchLucid.Application.InfraEvidence;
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
public sealed class SqlInventoryChangeMaterializeDeliveryFailureTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Conflicting_delivery_checkpoint_aborts_materialize_without_committing_resources()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        Guid tenant = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenant, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        string subscription = Guid.NewGuid().ToString("D");
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);

        try
        {
            await SeedProjectAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId);
            Guid snapshot = await SeedSnapshotAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId, subscription,
                new DateTime(2025, 1, 6, 0, 0, 0, DateTimeKind.Utc));

            await seed.ExecuteAsync("""
                INSERT dbo.InventoryChangeDeliveryCheckpointApplied
                    (TenantId, WorkspaceId, ProjectId, SubscriptionId, Ordinal, ObservationId, Payload)
                VALUES (@TenantId, @WorkspaceId, @ProjectId, @SubscriptionId, 1, @ObservationId, N'{"stale":true}');
                """, new
            {
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                SubscriptionId = subscription,
                ObservationId = snapshot.ToString("D"),
            });

            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes("resources"));
            InventoryChangeDeliveryCheckpointWrite checkpoint =
                InventoryChangeDeliveryObservationFactory.ForMaterializedCapture(
                    snapshot, hash, AzureInventoryCaptureStatus.Succeeded, subscription, 1);

            await Assert.ThrowsAnyAsync<Exception>(() => snapshots.MaterializeSnapshotAsync(scope, snapshot,
                new AzureInventorySnapshotMaterializeWriteRequest
                {
                    DeliveryCheckpoint = checkpoint,
                    CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                    CompletenessScore = 1m,
                    ResourceCount = 1,
                    ContentHashSha256 = hash,
                    SubscriptionId = subscription,
                    Resources =
                    [
                        new AzureInventoryResourceRecord
                        {
                            ResourceRowId = Guid.NewGuid(),
                            SnapshotId = snapshot,
                            TenantId = tenant,
                            CloudResourceId = Guid.NewGuid(),
                            AzureResourceId =
                                $"/subscriptions/{subscription}/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe",
                            ResourceType = "Microsoft.Network/privateEndpoints",
                            SubscriptionId = subscription,
                        },
                    ],
                }));

            Assert.Equal(0, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.AzureInventoryResources WHERE TenantId = @tenant;", new { tenant }));
            Assert.Equal(1, await seed.ExecuteScalarAsync<int>(
                """
                SELECT COUNT(*) FROM dbo.InventoryChangeDeliveryCheckpointApplied
                WHERE TenantId = @TenantId AND ObservationId = @ObservationId;
                """,
                new { scope.TenantId, ObservationId = snapshot.ToString("D") }));
        }
        finally
        {
            await seed.ExecuteAsync("""
                DELETE FROM dbo.InventoryChangeDeliveryCheckpointApplied WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventoryResources WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId = @tenant;
                DELETE FROM dbo.Projects WHERE TenantId = @tenant;
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId = @tenant;
                DELETE FROM dbo.Tenants WHERE Id = @tenant;
                """, new { tenant });
        }
    }

    private static Task<int> SeedProjectAsync(SqlConnection db, Guid tenant, Guid workspace, Guid project) =>
        db.ExecuteAsync("""
            INSERT dbo.Tenants (Id, Name, Slug, Tier, EntraTenantId)
              VALUES (@tenant, N'FND-124 test tenant', @slug, N'Standard', NULL);
            INSERT dbo.TenantWorkspaces (Id, TenantId, Name, DefaultProjectId)
              VALUES (@workspace, @tenant, N'FND-124 test workspace', @project);
            INSERT dbo.Projects (Id, TenantId, WorkspaceId, Name, IsDeleted)
              VALUES (@project, @tenant, @workspace, N'FND-124 test project', 0);
            """, new { tenant, workspace, project, slug = "fnd124-" + tenant.ToString("N") });

    private static async Task<Guid> SeedSnapshotAsync(SqlConnection db, Guid tenant, Guid workspace, Guid project,
        string subscription, DateTime captured)
    {
        Guid snapshot = Guid.NewGuid(), package = Guid.NewGuid();
        await db.ExecuteAsync("""
            INSERT dbo.AzureExtractorPackages (PackageId, TenantId, WorkspaceId, ProjectId, CreatedUtc,
                 SchemaVersion, OriginalFileName, ManifestJson, PackageBytes)
              VALUES (@package, @tenant, @workspace, @project, SYSUTCDATETIME(), 1, N'test.zip', N'{}', 0x504B);
            INSERT dbo.AzureInventorySnapshots
                (SnapshotId, TenantId, WorkspaceId, ProjectId, PackageId, SubscriptionId, CapturedUtc,
                 CaptureStatus, ResourceCount, CompletenessScore, ContentHashSha256, CreatedUtc, UpdatedUtc)
              VALUES (@snapshot, @tenant, @workspace, @project, @package, @subscription, @captured,
                      @status, 1, 1, @hash, SYSUTCDATETIME(), SYSUTCDATETIME());
            """, new
        {
            snapshot,
            tenant,
            workspace,
            project,
            package,
            subscription,
            captured,
            status = (int)AzureInventoryCaptureStatus.Succeeded,
            hash = new byte[32],
        });
        return snapshot;
    }
}