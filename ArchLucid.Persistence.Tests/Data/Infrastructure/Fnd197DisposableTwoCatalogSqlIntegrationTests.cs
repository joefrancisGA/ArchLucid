using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Sql;
using ArchLucid.TestSupport;

using Dapper;

using FluentAssertions;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Data.Infrastructure;

/// <summary>
///     FND-197 phase 3: live disposable proof that tenant-plane and SecureNow-plane catalogs maintain
///     separate DbUp journals and that SecureNow operator DDL is isolated (no <c>dbo.Runs</c> FK).
/// </summary>
[Trait("Category", "SqlIntegration")]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", "Integration")]
[Trait("Suite", "Persistence")]
public sealed class Fnd197DisposableTwoCatalogSqlIntegrationTests
{
    [SkippableFact]
    public async Task Tenant_and_SecureNow_catalogs_have_separate_journals_and_isolated_operator_tables()
    {
        string architectureConnectionString =
            CreateEphemeralCatalogConnectionStringOrSkip(nameof(Fnd197DisposableTwoCatalogSqlIntegrationTests) + "Arch");

        string secureNowConnectionString =
            CreateEphemeralCatalogConnectionStringOrSkip(nameof(Fnd197DisposableTwoCatalogSqlIntegrationTests) + "Sn");

        try
        {
            await SqlServerTestCatalogCommands.EnsureCatalogExistsAsync(architectureConnectionString, CancellationToken.None);
            await SqlServerTestCatalogCommands.EnsureCatalogExistsAsync(secureNowConnectionString, CancellationToken.None);

            Action runTenant = () => DatabaseMigrator.RunTenant(architectureConnectionString);
            runTenant.Should().NotThrow("tenant-plane DbUp must stamp its own journal on the architecture catalog");

            Action runSecureNow = () => DatabaseMigrator.RunSecureNowProductLineCatalog(secureNowConnectionString);
            runSecureNow.Should().NotThrow("SecureNow-plane DbUp must stamp a separate journal on the product-line catalog");

            SqlConnectionFactory secureNowFactory = new(secureNowConnectionString);
            SqlSchemaBootstrapper secureNowBootstrapper = new(
                secureNowFactory,
                PersistenceScriptPaths.ResolveSecureNowProductLineScriptPath());

            Action bootstrap = () => secureNowBootstrapper.EnsureSchemaAsync(CancellationToken.None).GetAwaiter().GetResult();
            bootstrap.Should().NotThrow("ArchLucid.SecureNow.sql must bootstrap operator tables on the SecureNow catalog");

            await using SqlConnection architecture = new(architectureConnectionString);
            await architecture.OpenAsync();

            await using SqlConnection secureNow = new(secureNowConnectionString);
            await secureNow.OpenAsync();

            IReadOnlyList<string> architectureJournal = await ReadJournalScriptNamesAsync(architecture);
            IReadOnlyList<string> secureNowJournal = await ReadJournalScriptNamesAsync(secureNow);

            architectureJournal.Should().NotBeEmpty();
            secureNowJournal.Should().NotBeEmpty();
            architectureJournal.Should().NotContain(name => SqlMigrationPlanes.IsSecureNowPlaneScript(name));
            secureNowJournal.Should().OnlyContain(name => SqlMigrationPlanes.IsSecureNowPlaneScript(name));
            architectureJournal.Intersect(secureNowJournal).Should().BeEmpty("journals must not share stamped script names across catalogs");

            int runsForeignKeysOnSecureNow = await CountSecureNowTablesReferencingRunsAsync(secureNow);
            runsForeignKeysOnSecureNow.Should().Be(0);

            await AssertObjectMissingAsync(architecture, "dbo.SecureNowCollectionRuns");

            await AssertObjectPresentAsync(secureNow, "dbo.SecureNowCollectionRuns");

            Guid tenantId = Guid.NewGuid();
            Guid workspaceId = Guid.NewGuid();
            Guid projectId = Guid.NewGuid();
            Guid runId = Guid.NewGuid();

            await secureNow.ExecuteAsync(
                """
                INSERT INTO dbo.SecureNowCollectionRuns
                    (TenantId, WorkspaceId, ProjectId, RunId, AgentVersion, StartedUtc, Status)
                VALUES
                    (@tenantId, @workspaceId, @projectId, @runId, N'fnd197-disposable-sql', SYSUTCDATETIME(), 0);
                """,
                new { tenantId, workspaceId, projectId, runId });

            int rowCount = await secureNow.ExecuteScalarAsync<int>(
                """
                SELECT COUNT(*)
                FROM dbo.SecureNowCollectionRuns
                WHERE TenantId = @tenantId AND RunId = @runId;
                """,
                new { tenantId, runId });

            rowCount.Should().Be(1);
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(architectureConnectionString);
            SqlServerTestCatalogCommands.DropCatalogIfExists(secureNowConnectionString);
        }
    }

    private static string CreateEphemeralCatalogConnectionStringOrSkip(string label)
    {
        try
        {
            string name = "ArchLucidFnd197" + label + Guid.NewGuid().ToString("N")[..8];

            return SqlServerIntegrationTestConnections.CreateEphemeralApiDatabaseConnectionString(name);
        }
        catch (InvalidOperationException ex)
        {
            Skip.If(true, ex.Message);
            throw new InvalidOperationException("Unreachable: Skip.If should throw.", ex);
        }
    }

    private static async Task<IReadOnlyList<string>> ReadJournalScriptNamesAsync(SqlConnection connection)
    {
        if (!await SchemaVersionsTableExistsAsync(connection))
            return Array.Empty<string>();

        IEnumerable<string> rows = await connection.QueryAsync<string>(
            "SELECT ScriptName FROM dbo.SchemaVersions ORDER BY ScriptName;");

        return rows.ToList();
    }

    private static async Task<bool> SchemaVersionsTableExistsAsync(SqlConnection connection)
    {
        int exists = await connection.ExecuteScalarAsync<int>(
            "SELECT CASE WHEN OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NOT NULL THEN 1 ELSE 0 END;");

        return exists != 0;
    }

    private static async Task<int> CountSecureNowTablesReferencingRunsAsync(SqlConnection connection)
    {
        return await connection.ExecuteScalarAsync<int>(
            """
            SELECT COUNT(*)
            FROM sys.foreign_keys AS fk
            INNER JOIN sys.tables AS parent ON fk.parent_object_id = parent.object_id
            INNER JOIN sys.tables AS referenced ON fk.referenced_object_id = referenced.object_id
            WHERE parent.name LIKE N'SecureNow%'
              AND referenced.name = N'Runs'
              AND SCHEMA_NAME(parent.schema_id) = N'dbo'
              AND SCHEMA_NAME(referenced.schema_id) = N'dbo';
            """);
    }

    private static async Task AssertObjectPresentAsync(SqlConnection connection, string twoPartName)
    {
        int exists = await connection.ExecuteScalarAsync<int>(
            "SELECT CASE WHEN OBJECT_ID(@name, N'U') IS NOT NULL THEN 1 ELSE 0 END;",
            new { name = twoPartName });

        exists.Should().Be(1, $"expected table {twoPartName}");
    }

    private static async Task AssertObjectMissingAsync(SqlConnection connection, string twoPartName)
    {
        int exists = await connection.ExecuteScalarAsync<int>(
            "SELECT CASE WHEN OBJECT_ID(@name, N'U') IS NOT NULL THEN 1 ELSE 0 END;",
            new { name = twoPartName });

        exists.Should().Be(0, $"table {twoPartName} must not exist on architecture-only DbUp catalog");
    }
}