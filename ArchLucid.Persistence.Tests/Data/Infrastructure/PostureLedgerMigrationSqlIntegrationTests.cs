using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.TestSupport;

using DbUp;
using DbUp.Engine;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Data.Infrastructure;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", "Integration")]
public sealed class PostureLedgerMigrationSqlIntegrationTests(SqlServerPersistenceFixture fixture)
{
    private const string Legacy449 = "ArchLucid.Persistence.Migrations.449_PostureObservationLedger.sql";
    private const string Repair452 = "ArchLucid.Persistence.Migrations.452_RepairPostureBaselineDesignationForeignKey.sql";

    [SkippableFact]
    public Task Fresh_tenant_catalog_records_both_resource_names_and_enforces_the_scoped_baseline() =>
        WithOwnedCatalogAsync(async connectionString =>
        {
            DatabaseMigrator.RunTenant(connectionString);
            DatabaseMigrator.RunTenant(connectionString);
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            var sample = await SeedBaselineAsync(connection);
            await VerifyRepairedCatalogAsync(connection, sample);
        });

    [SkippableFact]
    public Task Upgrade_from_448_applies_unjournaled_449_and_the_forward_repair() =>
        WithOwnedCatalogAsync(async connectionString =>
        {
            var ordered = DatabaseMigrator.GetOrderedTenantMigrationResourceNames().ToList();
            int legacyIndex = ordered.IndexOf(Legacy449);
            Assert.True(legacyIndex > 0 && ordered[legacyIndex - 1].Contains(".448_", StringComparison.Ordinal));
            DatabaseMigrator.RunExcludingTrailingScripts(connectionString, ordered.Count - legacyIndex);

            DatabaseMigrator.RunTenant(connectionString);
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            var sample = await SeedBaselineAsync(connection);
            await VerifyRepairedCatalogAsync(connection, sample);
        });

    [SkippableFact]
    public Task Forward_repair_preserves_bindings_when_449_is_already_journaled() =>
        WithOwnedCatalogAsync(async connectionString =>
        {
            var ordered = DatabaseMigrator.GetOrderedTenantMigrationResourceNames().ToList();
            int legacyIndex = ordered.IndexOf(Legacy449);
            Assert.True(legacyIndex > 0, "Expected the original posture resource.");
            DatabaseMigrator.RunExcludingTrailingScripts(connectionString, ordered.Count - legacyIndex);

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            using var resource = typeof(DatabaseMigrator).Assembly.GetManifestResourceStream(Legacy449);
            Assert.NotNull(resource);
            using var reader = new StreamReader(resource);
            string legacy = await reader.ReadToEndAsync();

            // Reproduce a catalog where standalone bootstrap created the posture tables before DbUp.
            // The original 449 was then journaled as a no-op, without a baseline FK on its binding table.
            const string wrongForeignKey = """
                    ,
                            CONSTRAINT FK_PostureBaselineBindings_Designation FOREIGN KEY
                                (TenantId, WorkspaceId, ProjectId, DesignationId)
                                REFERENCES dbo.AzureInventoryBaselines
                                    (TenantId, WorkspaceId, ProjectId, DesignationId)
                    """;
            Assert.Contains(wrongForeignKey, legacy, StringComparison.Ordinal);
            var originalUpgrade = DeployChanges.To.SqlDatabase(connectionString)
                .WithTransactionPerScript()
                .WithScripts(new[]
                {
                    new SqlScript("000_TestOnly_PreexistingStandaloneTables", legacy.Replace(wrongForeignKey, "", StringComparison.Ordinal)),
                    new SqlScript(Legacy449, legacy),
                })
                .Build()
                .PerformUpgrade();
            Assert.True(originalUpgrade.Successful, originalUpgrade.Error?.Message);
            var sample = await SeedBaselineAsync(connection);
            await InsertBindingAsync(connection, sample, sample.BaselineProject);
            await connection.CloseAsync();

            DatabaseMigrator.RunTenant(connectionString);
            await connection.OpenAsync();
            await VerifyRepairedCatalogAsync(connection, sample, existing: true);
        });

    private async Task WithOwnedCatalogAsync(Func<string, Task> run)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        string name = "ArchLucid449_" + Guid.NewGuid().ToString("N");
        var owned = new SqlConnectionStringBuilder(fixture.ConnectionString) { InitialCatalog = name, Pooling = false };
        var admin = new SqlConnectionStringBuilder(owned.ConnectionString) { InitialCatalog = "master" };
        await using (var connection = new SqlConnection(admin.ConnectionString))
        {
            await connection.OpenAsync();
            await using var create = new SqlCommand(
                """
                DECLARE @sql nvarchar(256) = N'CREATE DATABASE ' + QUOTENAME(@name);
                EXEC sys.sp_executesql @sql;
                """, connection) { CommandTimeout = 120 };
            create.Parameters.AddWithValue("@name", name);
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            await run(owned.ConnectionString);
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(owned.ConnectionString);
        }
    }

    private static async Task VerifyRepairedCatalogAsync(SqlConnection connection, Sample sample, bool existing = false)
    {
        await using var journal = connection.CreateCommand();
        journal.CommandText = "SELECT COUNT(*) FROM dbo.SchemaVersions WHERE ScriptName IN (@original, @repair);";
        journal.Parameters.AddWithValue("@original", Legacy449);
        journal.Parameters.AddWithValue("@repair", Repair452);
        Assert.Equal(2, (int)(await journal.ExecuteScalarAsync())!);

        if (!existing)
            await InsertBindingAsync(connection, sample, sample.BaselineProject);
        else
        {
            await using var preserved = connection.CreateCommand();
            preserved.CommandText = "SELECT COUNT(*) FROM dbo.PostureBaselineBindings WHERE DesignationId = @baseline;";
            preserved.Parameters.AddWithValue("@baseline", sample.Baseline);
            Assert.Equal(1, (int)(await preserved.ExecuteScalarAsync())!);
        }

        // The sibling has a valid observation. Only the baseline's project disagrees.
        var error = await Assert.ThrowsAsync<SqlException>(() => InsertBindingAsync(connection, sample, sample.SiblingProject));
        Assert.Equal(547, error.Number);
        Assert.Contains("FK_PostureBaselineBindings_ScopedBaseline", error.Message, StringComparison.Ordinal);

        // Snapshot retirement removes its baseline designation before the snapshot itself. Verify
        // designation retirement removes only its ledger binding, leaving both observations intact.
        await using var retire = connection.CreateCommand();
        retire.CommandText = """
            DELETE FROM dbo.AzureInventoryBaselines WHERE BaselineId = @baseline;
            SELECT (SELECT COUNT(*) FROM dbo.PostureBaselineBindings WHERE DesignationId = @baseline),
                   (SELECT COUNT(*) FROM dbo.PostureObservations WHERE SnapshotId = @snapshot);
            """;
        retire.Parameters.AddWithValue("@baseline", sample.Baseline);
        retire.Parameters.AddWithValue("@snapshot", sample.Snapshot);
        await using var result = await retire.ExecuteReaderAsync();
        Assert.True(await result.ReadAsync());
        Assert.Equal(0, result.GetInt32(0));
        Assert.Equal(2, result.GetInt32(1));
    }

    private static async Task<Sample> SeedBaselineAsync(SqlConnection connection)
    {
        var sample = new Sample(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.AzureExtractorPackages
                (PackageId, TenantId, WorkspaceId, ProjectId, CreatedUtc, SchemaVersion, OriginalFileName, ManifestJson, PackageBytes)
            VALUES (@package, @tenant, @workspace, @project, SYSUTCDATETIME(), 1, N'fixture.zip', N'{}', 0x01);
            INSERT INTO dbo.AzureInventorySnapshots
                (SnapshotId, TenantId, WorkspaceId, ProjectId, PackageId, CaptureStatus, CreatedUtc, UpdatedUtc)
            VALUES (@snapshot, @tenant, @workspace, @project, @package, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
            INSERT INTO dbo.AzureInventoryBaselines
                (BaselineId, TenantId, WorkspaceId, ProjectId, SnapshotId, BaselineKind, DesignatedBy, DesignatedUtc)
            VALUES (@baseline, @tenant, @workspace, @project, @snapshot, 0, N'fixture', SYSUTCDATETIME());
            INSERT INTO dbo.PostureObservations
                (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256, EffectiveUtc, PayloadSha256, ObservationJson)
            VALUES (@tenant, @workspace, @project, @subscription, @snapshot, @hash, SYSUTCDATETIME(), @hash, N'{}'),
                   (@tenant, @workspace, @sibling, @subscription, @snapshot, @hash, SYSUTCDATETIME(), @hash, N'{}');
            """;
        AddBindingParameters(command, sample, sample.BaselineProject);
        command.Parameters.AddWithValue("@package", sample.Package);
        command.Parameters.AddWithValue("@sibling", sample.SiblingProject);
        await command.ExecuteNonQueryAsync();
        return sample;
    }

    private static async Task InsertBindingAsync(SqlConnection connection, Sample sample, Guid project)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.PostureBaselineBindings
                (TenantId, WorkspaceId, ProjectId, DesignationId, SubscriptionId, SnapshotId, ProjectionSha256, AcceptedUtc)
            VALUES (@tenant, @workspace, @project, @baseline, @subscription, @snapshot, @hash, SYSUTCDATETIME());
            """;
        AddBindingParameters(command, sample, project);
        await command.ExecuteNonQueryAsync();
    }

    private static void AddBindingParameters(SqlCommand command, Sample sample, Guid project)
    {
        command.Parameters.AddWithValue("@tenant", sample.Tenant);
        command.Parameters.AddWithValue("@workspace", sample.Workspace);
        command.Parameters.AddWithValue("@project", project);
        command.Parameters.AddWithValue("@baseline", sample.Baseline);
        command.Parameters.AddWithValue("@snapshot", sample.Snapshot);
        command.Parameters.AddWithValue("@subscription", sample.Subscription);
        command.Parameters.AddWithValue("@hash", new byte[32]);
    }

    private sealed record Sample(Guid Tenant, Guid Workspace, Guid BaselineProject, Guid SiblingProject,
        Guid Baseline, Guid Snapshot, Guid Subscription, Guid Package);
}
