using ArchLucid.Core.Authority;
using ArchLucid.Persistence.Options;
using ArchLucid.Persistence.Orchestration;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Orchestration;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Suite", "SqlServer")]
public sealed class SqlTenantAuthorityPipelineConcurrencyGateSqlIntegrationTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Waiting_admission_reclaims_only_its_tenants_expired_lease_then_releases_its_own_slot()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        TestSqlConnectionFactory connections = new(fixture.ConnectionString);
        await using SqlConnection connection = await connections.CreateOpenConnectionAsync(CancellationToken.None);
        using CancellationTokenSource admission = new(TimeSpan.FromSeconds(30));

        Guid tenantId = Guid.NewGuid();
        Guid otherTenantId = Guid.NewGuid();
        Guid agingRunId = Guid.NewGuid();
        Guid freshRunId = Guid.NewGuid();
        Guid otherRunId = Guid.NewGuid();
        Guid waitingRunId = Guid.NewGuid();
        DateTimeOffset acquired = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        TimeSpan horizon = TimeSpan.FromHours(2);
        LeasePollClock clock = new(
            acquired + horizon - TimeSpan.FromSeconds(1),
            acquired + horizon,
            acquired + horizon + TimeSpan.FromSeconds(1));
        AuthorityPipelineOptions options = new()
        {
            Concurrency =
            {
                MaxConcurrentExecutionsPerTenant = 2,
                LeaseRecognitionHorizon = horizon,
                WaitPollMilliseconds = 10
            }
        };
        SqlTenantAuthorityPipelineConcurrencyGate gate = new(
            new SqlAuthorityPipelineTenantExecutionLeaseRepository(connections),
            new FixedOptionsMonitor<AuthorityPipelineOptions>(options),
            clock);

        try
        {
            const string seed = """
                                INSERT INTO dbo.AuthorityPipelineTenantExecutionLease (RunId, TenantId, AcquiredUtc)
                                VALUES (@AgingRunId, @TenantId, @AcquiredUtc),
                                       (@FreshRunId, @TenantId, @FreshUtc),
                                       (@OtherRunId, @OtherTenantId, @AcquiredUtc);
                                """;
            await connection.ExecuteAsync(new CommandDefinition(
                seed,
                new
                {
                    AgingRunId = agingRunId, FreshRunId = freshRunId, OtherRunId = otherRunId,
                    TenantId = tenantId, OtherTenantId = otherTenantId,
                    AcquiredUtc = acquired.UtcDateTime, FreshUtc = (acquired + horizon).UtcDateTime
                },
                cancellationToken: admission.Token));

            await using (IAsyncDisposable lease = await gate.AcquireExecutionSlotAsync(
                             tenantId, waitingRunId, failFastWhenUnavailable: false, cancellationToken: admission.Token))
            {
                Assert.Equal(3, clock.Polls); // Newer than, equal to, then older than the cutoff.
                Assert.Equal(new[] { freshRunId, waitingRunId }.Order(), await ReadRunsAsync(connection, tenantId));
                admission.Cancel();
            }

            Assert.Equal(new[] { freshRunId }, await ReadRunsAsync(connection, tenantId));
            Assert.Equal(new[] { otherRunId }, await ReadRunsAsync(connection, otherTenantId));
        }
        finally
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "DELETE FROM dbo.AuthorityPipelineTenantExecutionLease WHERE RunId IN @RunIds;",
                new { RunIds = new[] { agingRunId, freshRunId, otherRunId, waitingRunId } }));
        }
    }

    private static async Task<Guid[]> ReadRunsAsync(SqlConnection connection, Guid tenantId)
    {
        IEnumerable<Guid> runs = await connection.QueryAsync<Guid>(new CommandDefinition(
            "SELECT RunId FROM dbo.AuthorityPipelineTenantExecutionLease WHERE TenantId = @TenantId;",
            new { TenantId = tenantId }));
        return runs.Order().ToArray();
    }

    private sealed class LeasePollClock(params DateTimeOffset[] pollTimes) : TimeProvider
    {
        public int Polls { get; private set; }

        public override DateTimeOffset GetUtcNow()
        {
            if ((uint)Polls >= (uint)pollTimes.Length)
            {
                throw new InvalidOperationException(
                    $"LeasePollClock was polled {Polls + 1} times but only {pollTimes.Length} poll times were configured.");
            }

            return pollTimes[Polls++];
        }
    }
}
