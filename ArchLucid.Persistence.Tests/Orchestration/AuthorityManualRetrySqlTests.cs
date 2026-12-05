using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Orchestration;
using ArchLucid.Persistence.Repositories;
using ArchLucid.Persistence.Tests.Support;
using ArchLucid.TestSupport;

using Dapper;

using Microsoft.Data.SqlClient;

using Moq;

namespace ArchLucid.Persistence.Tests.Orchestration;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Suite", "Core")]
public sealed class AuthorityManualRetrySqlTests(SqlServerPersistenceFixture fixture)
{
    private static readonly ProjectScopeKey Scope =
        ProjectScopeKey.Create(ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);

    private const string Canceled = """{"failureClass":"canceled","reasonCode":"user_requested"}""";
    private const string Payload = """{"fixture":"manual-retry"}""";

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancellation_before_claim_or_during_execution_denies_publication(bool claimFirst)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(45));
        CancellationToken ct = budget.Token;
        TestSqlConnectionFactory factory = new(fixture.ConnectionString);
        DapperAuthorityPipelineWorkRepository repository = new(factory);
        Guid runId = await SeedReopenedAsync(repository, factory, ct);
        AuthorityPipelineWorkOutboxEntry? entry = claimFirst ? await LeaseAsync(repository, runId, ct) : null;
        if (entry is not null)
            Assert.True(await repository.CanContinueManualRetryAsync(Scope, entry, null, null, ct));

        ProjectScopeKey foreign = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid());
        Assert.Equal(AuthorityManualRetryCancellation.NotOwned,
            await repository.TryCancelManualRetryAsync(foreign, runId, Canceled, TimeProvider.System.UtcNowDateTime(), ct));
        Assert.Equal(AuthorityManualRetryCancellation.Canceled,
            await repository.TryCancelManualRetryAsync(Scope, runId, Canceled, TimeProvider.System.UtcNowDateTime(), ct));

        if (entry is null)
        {
            using IDisposable ambient = AmbientScopeContext.Push(DrainScope());
            Assert.DoesNotContain(await repository.DequeuePendingAsync(25, 60, ct), row => row.RunId == runId);
        }
        else
        {
            Assert.False(await repository.CanContinueManualRetryAsync(Scope, entry, null, null, ct));
            await using SqlConnection fence = await factory.CreateOpenConnectionAsync(ct);
            await using (SqlTransaction publication = (SqlTransaction)await fence.BeginTransactionAsync(ct))
            {
                Assert.False(await repository.CanContinueManualRetryAsync(Scope, entry, fence, publication, ct));
                await publication.RollbackAsync(ct);
            }

            Assert.False(await repository.FinishManualRetryDeliveryAsync(entry, null, "late worker failure", ct,
                """{"failureClass":"pipelineDeadLetter"}"""));
            Assert.False(await repository.FinishManualRetryDeliveryAsync(entry, null, null, ct));
        }

        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);
        Assert.Equal(Canceled, await connection.QuerySingleAsync<string>(new CommandDefinition(
            "SELECT LastFailureReason FROM dbo.Runs WHERE RunId = @runId AND GoldenManifestId IS NULL",
            new { runId }, cancellationToken: ct)));
    }

    [SkippableFact]
    public async Task Terminal_worker_update_is_atomic_and_a_stale_legacy_delivery_cannot_consume_it()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(45));
        CancellationToken ct = budget.Token;
        TestSqlConnectionFactory factory = new(fixture.ConnectionString);
        DapperAuthorityPipelineWorkRepository repository = new(factory);
        Guid runId = await SeedReopenedAsync(repository, factory, ct);
        AuthorityPipelineWorkOutboxEntry entry = await LeaseAsync(repository, runId, ct);
        const string terminal = """{"failureClass":"pipelineDeadLetter"}""";

        await repository.MarkProcessedAsync(entry.OutboxId, ct);
        await repository.RecordDeadLetterAsync(entry.OutboxId, "stale worker", ct);
        await repository.RecordBackoffAfterProcessingFailureAsync(entry.OutboxId, TimeProvider.System.UtcNowDateTime(),
            "stale worker", ct);
        Assert.True(await repository.CanContinueManualRetryAsync(Scope, entry, null, null, ct));
        Assert.True(await repository.FinishManualRetryDeliveryAsync(entry, null, "current worker", ct, terminal));
        Assert.True(await repository.HasBoundManualRetryOperationAsync(Scope, runId, 1, ct));

        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM dbo.Runs r
            JOIN dbo.AuthorityPipelineWorkOutbox o ON o.RunId = r.RunId AND o.ManualRetryGeneration = r.RetryCount
            WHERE r.RunId = @runId AND r.LegacyRunStatus = N'Failed' AND r.LastFailureReason = @terminal
              AND o.DeadLetteredUtc IS NOT NULL AND o.ProcessedUtc IS NULL AND o.AttemptCount = 1
            """, new { runId, terminal }, cancellationToken: ct)));
    }

    [SkippableFact]
    public async Task Publication_holding_the_run_lock_wins_over_cancel()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(45));
        CancellationToken ct = budget.Token;
        TestSqlConnectionFactory factory = new(fixture.ConnectionString);
        DapperAuthorityPipelineWorkRepository repository = new(factory);
        Guid runId = await SeedReopenedAsync(repository, factory, ct);
        AuthorityPipelineWorkOutboxEntry entry = await LeaseAsync(repository, runId, ct);

        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);
        await using SqlTransaction publication = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        Assert.True(await repository.CanContinueManualRetryAsync(Scope, entry, connection, publication, ct));

        Task<AuthorityManualRetryCancellation> cancel = repository.TryCancelManualRetryAsync(
            Scope, runId, Canceled, TimeProvider.System.UtcNowDateTime(), ct);
        Assert.NotSame(cancel, await Task.WhenAny(cancel, Task.Delay(TimeSpan.FromMilliseconds(150), ct)));

        // Exercise the real narrow publication write with a fixture manifest identifier.
        Guid manifestId = Guid.NewGuid();
        SqlRunRepository runs = new(factory, Mock.Of<IAuthorityRunListConnectionFactory>(), Mock.Of<ITenantRepository>());
        await runs.MarkAuthorityPipelineCommittedAsync(DrainScope(), runId, manifestId,
            TimeProvider.System.UtcNowDateTime(), ct, connection, publication);
        await publication.CommitAsync(ct);

        Assert.Equal(AuthorityManualRetryCancellation.AlreadyTerminal, await cancel);
        Assert.True(await repository.FinishManualRetryDeliveryAsync(entry, null, null, ct));
        Assert.Equal("Committed", await connection.QuerySingleAsync<string>(new CommandDefinition(
            "SELECT LegacyRunStatus FROM dbo.Runs WHERE RunId = @runId AND GoldenManifestId = @manifestId AND LastFailureReason IS NULL",
            new { runId, manifestId }, cancellationToken: ct)));
    }

    private static async Task<AuthorityPipelineWorkOutboxEntry> LeaseAsync(
        DapperAuthorityPipelineWorkRepository repository, Guid runId, CancellationToken ct)
    {
        // Tests in this collection share a SQL catalog; use the scoped drain and exact run identity.
        using IDisposable ambient = AmbientScopeContext.Push(DrainScope());
        var batch = await repository.DequeuePendingAsync(25, 60, ct);
        return Assert.Single(batch, entry => entry.RunId == runId && entry.ManualRetryGeneration == 1);
    }

    private static ScopeContext DrainScope() => new()
    {
        TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
    };

    private static async Task<Guid> SeedReopenedAsync(DapperAuthorityPipelineWorkRepository repository,
        TestSqlConnectionFactory factory, CancellationToken ct)
    {
        Guid runId = Guid.NewGuid();
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);
        await AuthorityRunChainTestSeed.InsertRunAsync(
            connection, Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, runId, "manual-retry-test", ct);
        await repository.EnqueueAsync(runId, Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, Payload, ct);
        await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.AuthorityPipelineWorkOutbox SET DeadLetteredUtc = SYSUTCDATETIME() WHERE RunId = @runId;
            UPDATE dbo.Runs SET LegacyRunStatus = N'Retrying', RetryCount = 1 WHERE RunId = @runId;
            """, new { runId }, transaction, cancellationToken: ct));
        Assert.True(await repository.TryReopenDeadLetterAsync(Scope, runId, Payload, 1, connection, transaction, ct));
        Assert.False(await repository.TryReopenDeadLetterAsync(Scope, runId, Payload, 1, connection, transaction, ct));
        await transaction.CommitAsync(ct);
        Assert.True(await repository.HasBoundManualRetryOperationAsync(Scope, runId, 1, ct));
        Assert.False(await repository.HasBoundManualRetryOperationAsync(Scope, runId, 2, ct));
        return runId;
    }
}
