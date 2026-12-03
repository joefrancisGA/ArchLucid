using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.HistoricalImpact;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
public sealed class Fnd107MigrationJournalProofTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Renumbered_447_DbUp_upgrade_preserves_index_rows_and_the_old_443_journal_entry()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        CancellationToken ct = CancellationToken.None;
        string current = Assert.Single(DatabaseMigrator.GetOrderedTenantMigrationResourceNames(),
            n => n.EndsWith(".447_HistoricalImpactIndex.sql", StringComparison.Ordinal));
        string old = current.Replace(".447_HistoricalImpactIndex.sql", ".443_HistoricalImpactIndex.sql",
            StringComparison.Ordinal);
        Assert.DoesNotContain(old, DatabaseMigrator.GetOrderedTenantMigrationResourceNames());

        SqlConnectionFactory connections = new(fixture.ConnectionString);
        var ids = new
        {
            Tenant = Guid.NewGuid(), Workspace = Guid.NewGuid(), Project = Guid.NewGuid(),
            Package = Guid.NewGuid(), Source = Guid.NewGuid()
        };

        // Reconstruct the old full resource-name journal shape only in the owned, disposable
        // test catalog. The current schema was created by the actual embedded migration.
        await using (SqlConnection db = await connections.CreateOpenConnectionAsync(ct))
        {
            Assert.Equal(1, await db.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(*) FROM dbo.SchemaVersions WHERE ScriptName = @current;", new { current }, cancellationToken: ct)));
            Assert.Equal(1, await db.ExecuteAsync(new CommandDefinition(
                "UPDATE dbo.SchemaVersions SET ScriptName = @old WHERE ScriptName = @current;",
                new { old, current }, cancellationToken: ct)));
            await db.ExecuteAsync(new CommandDefinition("""
                INSERT dbo.AzureExtractorPackages
                    (PackageId,TenantId,WorkspaceId,ProjectId,RunId,CreatedUtc,SchemaVersion,OriginalFileName,ManifestJson,PackageBytes)
                VALUES (@Package,@Tenant,@Workspace,@Project,NULL,SYSUTCDATETIME(),1,N'fnd107-proof.zip',N'{}',0x00);
                INSERT dbo.AzureInventorySnapshots
                    (SnapshotId,TenantId,WorkspaceId,ProjectId,PackageId,CaptureStatus,CapturedUtc,CreatedUtc,UpdatedUtc)
                VALUES (@Source,@Tenant,@Workspace,@Project,@Package,1,SYSUTCDATETIME(),SYSUTCDATETIME(),SYSUTCDATETIME());
                INSERT dbo.HistoricalImpactSources
                    (TenantId,WorkspaceId,ProjectId,Product,SourceId,SnapshotId,ProjectionSha256,ProjectionJson,HasIncompleteLineage)
                VALUES (@Tenant,@Workspace,@Project,2,@Source,@Source,CONVERT(binary(32),0x01),N'{}',1);
                INSERT dbo.HistoricalImpactComponents
                    (TenantId,WorkspaceId,ProjectId,Product,ComponentKind,ComponentIdSha256,SourceId)
                VALUES (@Tenant,@Workspace,@Project,2,1,CONVERT(binary(32),0x02),@Source);
                """, ids, cancellationToken: ct));
        }

        DatabaseMigrator.RunTenant(fixture.ConnectionString);
        DatabaseMigrator.RunTenant(fixture.ConnectionString);

        await using SqlConnection verified = await connections.CreateOpenConnectionAsync(ct);
        const string journalCount = "SELECT COUNT(*) FROM dbo.SchemaVersions WHERE ScriptName = @name;";
        foreach (string name in new[] { old, current })
            Assert.Equal(1, await verified.ExecuteScalarAsync<int>(new CommandDefinition(journalCount,
                new { name }, cancellationToken: ct)));
        Assert.Equal("{}", await verified.ExecuteScalarAsync<string>(new CommandDefinition("""
            SELECT ProjectionJson FROM dbo.HistoricalImpactSources
            WHERE TenantId=@Tenant AND WorkspaceId=@Workspace AND ProjectId=@Project AND SourceId=@Source;
            """, ids, cancellationToken: ct)));
        Assert.Equal(1, await verified.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM dbo.HistoricalImpactComponents
            WHERE TenantId=@Tenant AND WorkspaceId=@Workspace AND ProjectId=@Project AND SourceId=@Source;
            """, ids, cancellationToken: ct)));
    }
}
