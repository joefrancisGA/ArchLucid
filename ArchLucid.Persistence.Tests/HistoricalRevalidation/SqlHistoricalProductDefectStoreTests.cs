using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.HistoricalRevalidation;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;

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

    [SkippableFact]
    public async Task Concurrent_creates_keep_one_draft_and_return_a_conflict_for_the_other()
    {
        await WithDisposableSystemCatalogAsync(async connectionString =>
        {
            Guid defectId = Guid.NewGuid();
            HistoricalProductDefectRecord draft = CreateDraft(defectId);
            HistoricalProductDefectWriteOutcome[] outcomes = await RunCompetingWritesAsync(
                connectionString,
                (store, index, ct) => store.CreateDraftAsync(draft with { CreatedBy = $"operator-{index}" }, ct));

            Assert.Single(outcomes, outcome => outcome == HistoricalProductDefectWriteOutcome.Created);
            Assert.Single(outcomes, outcome => outcome == HistoricalProductDefectWriteOutcome.Conflict);

            SqlHistoricalProductDefectStore store = new(new DedicatedSystemSqlConnectionFactory(connectionString));
            HistoricalProductDefectRecord? saved = await store.ReadAsync(defectId, CancellationToken.None);
            Assert.NotNull(saved);
            Assert.Equal(HistoricalProductDefectStatus.Draft, saved.Status);
            Assert.Equal($"operator-{Array.IndexOf(outcomes, HistoricalProductDefectWriteOutcome.Created)}", saved.CreatedBy);
        });
    }

    [SkippableFact]
    public async Task Concurrent_image_and_confirmation_retries_keep_the_first_committed_values()
    {
        await WithDisposableSystemCatalogAsync(async connectionString =>
        {
            Guid defectId = Guid.NewGuid();
            HistoricalProductDefectRecord draft = CreateDraft(defectId);
            SqlHistoricalProductDefectStore store = new(new DedicatedSystemSqlConnectionFactory(connectionString));
            Assert.Equal(HistoricalProductDefectWriteOutcome.Created, await store.CreateDraftAsync(draft, CancellationToken.None));
            string[] imageIds = [Image, "sha256:" + new string('c', 64)];

            HistoricalProductDefectWriteOutcome[] bindings = await RunCompetingWritesAsync(
                connectionString,
                (writer, index, ct) => writer.AddImageAsync(defectId, ImageBinding() with { ImageId = imageIds[index] }, ct));
            Assert.Single(bindings, outcome => outcome == HistoricalProductDefectWriteOutcome.Updated);
            Assert.Single(bindings, outcome => outcome == HistoricalProductDefectWriteOutcome.Conflict);

            HistoricalProductDefectWriteOutcome[] confirmations = await RunCompetingWritesAsync(
                connectionString,
                (writer, index, ct) => writer.ConfirmAsync(defectId, $"confirmer-{index}", draft.CreatedUtc.AddMinutes(index + 1), ct));
            Assert.Single(confirmations, outcome => outcome == HistoricalProductDefectWriteOutcome.Confirmed);
            Assert.Single(confirmations, outcome => outcome == HistoricalProductDefectWriteOutcome.AlreadyConfirmed);

            HistoricalProductDefectRecord? saved = await store.ReadAsync(defectId, CancellationToken.None);
            Assert.NotNull(saved);
            Assert.Equal(HistoricalProductDefectStatus.Confirmed, saved.Status);
            Assert.Equal(imageIds[Array.IndexOf(bindings, HistoricalProductDefectWriteOutcome.Updated)], Assert.Single(saved.Images).ImageId);
            int winner = Array.IndexOf(confirmations, HistoricalProductDefectWriteOutcome.Confirmed);
            Assert.Equal($"confirmer-{winner}", saved.ConfirmedBy);
            Assert.Equal(draft.CreatedUtc.AddMinutes(winner + 1), saved.ConfirmedUtc);
        });
    }

    private static HistoricalProductDefectRecord CreateDraft(Guid defectId) => new(
        defectId, HistoricalProductDefectStatus.Draft, HistoricalLineage.ComponentKind.Component,
        "shared-component", ["1.0.0"], [Digest], Severity.Critical, "1.0.1", Digest, "operator",
        new DateTimeOffset(2026, 12, 5, 18, 0, 0, TimeSpan.Zero), null, null, []);

    private static async Task<HistoricalProductDefectWriteOutcome[]> RunCompetingWritesAsync(
        string connectionString,
        Func<SqlHistoricalProductDefectStore, int, CancellationToken, Task<HistoricalProductDefectWriteOutcome>> attempt)
    {
        using CancellationTokenSource deadline = new(TimeSpan.FromSeconds(30));
        CancellationToken ct = deadline.Token;
        string applicationName = "Fnd108CompetingWrites" + Guid.NewGuid().ToString("N");
        SqlConnectionStringBuilder writers = new(connectionString) { ApplicationName = applicationName };

        await using SqlConnection blocker = new(connectionString);
        await using SqlConnection observer = new(connectionString);
        await blocker.OpenAsync(ct);
        await observer.OpenAsync(ct);
        await using SqlTransaction transaction = (SqlTransaction)await blocker.BeginTransactionAsync(ct);
        // A shared table lock permits the old existence reads while holding back both inserts.
        // Observe both SQL requests waiting before releasing it instead of relying on scheduling.
        await using SqlCommand hold = new("SELECT COUNT_BIG(*) FROM dbo.HistoricalProductDefects WITH (TABLOCK, HOLDLOCK)", blocker, transaction);
        await hold.ExecuteScalarAsync(ct);

        SqlHistoricalProductDefectStore store = new(new DedicatedSystemSqlConnectionFactory(writers.ConnectionString));
        Task<HistoricalProductDefectWriteOutcome>[] tasks = [attempt(store, 0, ct), attempt(store, 1, ct)];
        bool bothBlocked = false;
        HistoricalProductDefectWriteOutcome[] outcomes;
        try
        {
            await using SqlCommand waiting = new(
                """
                SELECT COUNT(*) FROM sys.dm_exec_requests AS r
                INNER JOIN sys.dm_exec_sessions AS s ON s.session_id = r.session_id
                WHERE s.program_name = @app AND r.blocking_session_id > 0
                """, observer);
            waiting.Parameters.AddWithValue("@app", applicationName);

            while (!tasks.Any(task => task.IsCompleted))
            {
                if (Convert.ToInt32(await waiting.ExecuteScalarAsync(ct)) == tasks.Length)
                {
                    bothBlocked = true;
                    break;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(25), ct);
            }
        }
        finally
        {
            await transaction.RollbackAsync(CancellationToken.None);
            outcomes = await Task.WhenAll(tasks);
        }

        Assert.True(bothBlocked, "Both writes must reach SQL and block before the shared lock is released.");
        return outcomes;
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