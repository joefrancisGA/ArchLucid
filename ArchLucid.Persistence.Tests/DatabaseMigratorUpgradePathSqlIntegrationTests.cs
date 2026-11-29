using System.Globalization;

using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests;

/// <summary>
///     Verifies DbUp can migrate from Nâˆ’1 (all scripts except the latest) and then apply the tail in a second run (CI
///     upgrade path).
/// </summary>
[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class DatabaseMigratorUpgradePathSqlIntegrationTests(SqlServerPersistenceFixture fixture)
{
    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Duplicate_443_deployed_identities_are_distinct_on_fresh_and_upgrade_catalogs(bool upgrade)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        const string authority = ".443_AuthorityFindingsReviewDrafts.sql";
        const string historical = ".443_HistoricalImpactIndex.sql";
        string connectionString = new SqlConnectionStringBuilder(fixture.ConnectionString)
        {
            InitialCatalog = $"ArchLucidMigr443_{Guid.NewGuid():N}",
        }.ConnectionString;
        CancellationToken ct = CancellationToken.None;
        await SqlServerTestCatalogCommands.EnsureCatalogExistsAsync(connectionString, ct);

        try
        {
            if (upgrade)
            {
                IReadOnlyList<string> ordered = DatabaseMigrator.GetOrderedTenantMigrationResourceNames();
                int throughAuthority = ordered
                    .TakeWhile(name => !name.EndsWith(authority, StringComparison.Ordinal))
                    .Count() + 1;
                Assert.InRange(throughAuthority, 1, ordered.Count - 1);
                DatabaseMigrator.RunExcludingTrailingScripts(connectionString, ordered.Count - throughAuthority);
                Assert.Equal(1, await CountJournalRowsAsync(authority));
                Assert.Equal(0, await CountJournalRowsAsync(historical));
            }

            DatabaseMigrator.Run(connectionString);
            Assert.False(DatabaseMigrator.IsTenantUpgradeRequired(connectionString));
            DatabaseMigrator.Run(connectionString);
            Assert.Equal(1, await CountJournalRowsAsync(authority));
            Assert.Equal(1, await CountJournalRowsAsync(historical));

            await using SqlConnection connection = new(connectionString);
            await connection.OpenAsync(ct);
            await using SqlCommand tables = new("""
                SELECT COUNT(*) FROM sys.tables
                WHERE object_id IN (OBJECT_ID(N'dbo.AuthorityFindingsReviewDrafts'),
                    OBJECT_ID(N'dbo.HistoricalImpactSources'), OBJECT_ID(N'dbo.HistoricalImpactComponents'))
                """, connection);
            Assert.Equal(3, Convert.ToInt32(await tables.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture));
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(connectionString);
        }

        async Task<int> CountJournalRowsAsync(string suffix)
        {
            await using SqlConnection connection = new(connectionString);
            await connection.OpenAsync(ct);
            await using SqlCommand command = new("""
                SELECT COUNT(*) FROM dbo.SchemaVersions
                WHERE RIGHT(ScriptName, LEN(@suffix)) = @suffix
                """, connection);
            command.Parameters.AddWithValue("@suffix", suffix);
            return Convert.ToInt32(await command.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
        }
    }

    [SkippableFact]
    public async Task RunExcludingLatest_then_full_run_succeeds()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string suffix = Guid.NewGuid().ToString("N")[..10];
        string databaseName = "ArchLucidMigr_" + suffix;

        SqlConnectionStringBuilder builder = new(fixture.ConnectionString) { InitialCatalog = databaseName };

        string catalogConnectionString = builder.ConnectionString;

        await SqlServerTestCatalogCommands.EnsureCatalogExistsAsync(catalogConnectionString, CancellationToken.None);

        DatabaseMigrator.RunExcludingTrailingScripts(catalogConnectionString, 1);
        DatabaseMigrator.Run(catalogConnectionString);

        await using SqlConnection connection = new(catalogConnectionString);
        await connection.OpenAsync(CancellationToken.None);

        await using SqlCommand command = new(
            """
            SELECT COL_LENGTH('dbo.PolicyPackAssignments', 'ArchivedUtc') AS Len;
            """,
            connection);

        object? scalar = await command.ExecuteScalarAsync(CancellationToken.None);
        scalar.Should().NotBe(DBNull.Value);
        Convert.ToInt32(scalar, CultureInfo.InvariantCulture).Should().BeGreaterThan(0);
    }
}
