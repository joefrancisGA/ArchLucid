using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.HistoricalRevalidation;
using ArchLucid.TestSupport;

using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Persistence.Tests.HistoricalRevalidation;

[Trait("Category", "SqlServerContainer")]
[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
public sealed class SqlHistoricalProductDefectStoreTests
{
    private static readonly string Digest = new('a', 64);
    private static readonly string Image = "sha256:" + new string('b', 64);

    [SkippableFact]
    public async Task Confirmed_defect_workflow_is_idempotent_and_lists_catalog_bindings_only()
    {
        await WithDisposableSystemCatalogAsync(async connectionString =>
        {
            SqlHistoricalProductDefectStore store = new(new DedicatedSystemSqlConnectionFactory(connectionString));
            Guid defectId = Guid.NewGuid();
            DateTimeOffset now = new(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);
            HistoricalProductDefectRecord draft = new(
                defectId,
                HistoricalProductDefectStatus.Draft,
                HistoricalLineage.ComponentKind.Component,
                "shared-component",
                ["1.0.0"],
                [Digest],
                Severity.Critical,
                "1.0.1",
                Digest,
                "operator",
                now,
                null,
                null,
                []);
            Assert.Equal(HistoricalProductDefectWriteOutcome.Created, await store.CreateDraftAsync(draft, CancellationToken.None));
            Assert.Equal(HistoricalProductDefectWriteOutcome.Conflict, await store.CreateDraftAsync(draft, CancellationToken.None));
            Assert.Equal(HistoricalProductDefectWriteOutcome.ImageRequired, await store.ConfirmAsync(defectId, "operator", now, CancellationToken.None));
            Assert.Equal(HistoricalProductDefectWriteOutcome.Updated, await store.AddImageAsync(defectId, ImageBinding(), CancellationToken.None));
            Assert.Equal(HistoricalProductDefectWriteOutcome.Confirmed, await store.ConfirmAsync(defectId, "operator", now, CancellationToken.None));
            Assert.Equal(HistoricalProductDefectWriteOutcome.AlreadyConfirmed, await store.AddImageAsync(defectId, ImageBinding() with { Product = "SecureNow" }, CancellationToken.None));

            HistoricalProductDefectRecord? read = await store.ReadAsync(defectId, CancellationToken.None);
            Assert.NotNull(read);
            Assert.Equal(HistoricalProductDefectStatus.Confirmed, read.Status);
            Assert.Single(read.Images);

            IReadOnlyList<HistoricalProductDefectImageBinding> catalog =
                await store.ReadConfirmedImageBindingsAsync(CancellationToken.None);
            Assert.Equal(Image, Assert.Single(catalog).ImageId);
        });
    }

    private static HistoricalProductDefectImageBinding ImageBinding() => new(
        "ArchLucid", "RecordedTyped", Image, "engine", "runtime", "dependency", "config", "schema", "canonical");

    private static async Task WithDisposableSystemCatalogAsync(Func<string, Task> test)
    {
        Skip.If(
            !OperatingSystem.IsWindows()
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable)),
            SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        string name = "ArchLucidProductDefect" + Guid.NewGuid().ToString("N");
        string connectionString = SqlServerIntegrationTestConnections.CreateEphemeralApiDatabaseConnectionString(name);
        SqlServerTestCatalogCommands.EnsureCatalogExists(connectionString);
        try
        {
            DatabaseMigrator.RunSystem(connectionString);
            await test(connectionString);
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(connectionString);
        }
    }
}