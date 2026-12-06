using ArchLucid.Persistence.Data.Repositories;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
public sealed class BackgroundJobFailureAttemptFenceSqlIntegrationTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Reclaimed_running_attempt_ignores_older_failure_but_accepts_its_own(bool terminal)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        // BackgroundJobs may be bootstrapped only by the host. Keep this schema fixture in the owned test catalog.
        const string fixtureSql = """
                                  IF OBJECT_ID(N'dbo.BackgroundJobs', N'U') IS NULL
                                      CREATE TABLE dbo.BackgroundJobs (
                                          JobId nvarchar(32) NOT NULL PRIMARY KEY,
                                          WorkUnitJson nvarchar(max) NOT NULL,
                                          State nvarchar(16) NOT NULL,
                                          CreatedUtc datetime2 NOT NULL,
                                          StartedUtc datetime2 NULL,
                                          CompletedUtc datetime2 NULL,
                                          Error nvarchar(max) NULL,
                                          FileName nvarchar(512) NULL,
                                          ContentType nvarchar(256) NULL,
                                          RetryCount int NOT NULL,
                                          MaxRetries int NOT NULL,
                                          ResultBlobName nvarchar(1024) NULL
                                      );
                                  """;
        await using SqlConnection connection = new(fixture.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(fixtureSql);

        BackgroundJobRepository repository = new(new TestSqlDbConnectionFactory(fixture.ConnectionString));
        string jobId = Guid.NewGuid().ToString("N");
        DateTimeOffset utcNow = DateTimeOffset.UtcNow;

        // The watchdog already reclaimed retry 0 and a new worker has claimed retry 1.
        await repository.InsertAsync(new BackgroundJobRow
        {
            JobId = jobId,
            WorkUnitJson = "{}",
            State = "Running",
            CreatedUtc = utcNow,
            StartedUtc = utcNow,
            RetryCount = 1,
            MaxRetries = 3,
        });

        if (terminal)
            await repository.MarkFailedTerminalAsync(jobId, "stale failure", 1);
        else
            Assert.False(await repository.MarkPendingRetryAsync(jobId, 1, "stale failure"));

        BackgroundJobRow active = Assert.IsType<BackgroundJobRow>(await repository.GetAsync(jobId));
        Assert.Equal("Running", active.State);
        Assert.Equal(1, active.RetryCount);
        Assert.Null(active.Error);
        Assert.NotNull(active.StartedUtc);
        Assert.Null(active.CompletedUtc);

        if (terminal)
            await repository.MarkFailedTerminalAsync(jobId, "current failure", 2);
        else
            Assert.True(await repository.MarkPendingRetryAsync(jobId, 2, "current failure"));

        BackgroundJobRow updated = Assert.IsType<BackgroundJobRow>(await repository.GetAsync(jobId));
        Assert.Equal(terminal ? "Failed" : "Pending", updated.State);
        Assert.Equal(2, updated.RetryCount);
        Assert.Equal("current failure", updated.Error);
        Assert.Equal(terminal, updated.CompletedUtc.HasValue);
        Assert.Equal(terminal, updated.StartedUtc.HasValue);
    }
}
