using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Reviews;
using ArchLucid.Core.Scoping;

using Microsoft.Data.SqlClient;

using Xunit;

namespace ArchLucid.Application.Tests.Reviews;

/// <summary>Fixture-only SQL store. Hosts do not register it.</summary>
[Trait("Category", "Integration")]
public sealed class ReviewReserveSqlConcurrencyTests
{
    [SkippableFact]
    public async Task Two_workers_release_the_same_pinned_critical_floor_exactly_once()
    {
        await using var fixture = await Fixture.CreateAsync();
        var (connection, table, scope, pin, receipt, ct) = fixture.Pins;
        var gate = new ReadBarrier();
        var worker1 = new ReviewWorkAdmission(new Store(connection, table, gate));
        var worker2 = new ReviewWorkAdmission(new Store(connection, table, gate));
        var outcomes = await Task.WhenAll(worker1.TryReleaseCriticalFloorAsync(scope, receipt, ct),
            worker2.TryReleaseCriticalFloorAsync(scope, receipt, ct));
        Assert.Single(outcomes, released => released);
        var reader = new Store(connection, table);
        var durable = Assert.IsType<ReviewWorkBudget>(await reader.ReadAsync(scope, ct));
        Assert.Equal(3L, durable.Revision);
        Assert.Equal(pin, durable.CriticalPlan);
        Assert.Equal(new ReviewWorkUnits(1, 3), durable.Remaining);
        Assert.Equal(default, durable.CriticalFloor);
        Assert.False(await new ReviewWorkAdmission(reader).TryReleaseCriticalFloorAsync(scope, receipt, ct));
        Assert.Null(await reader.ReadAsync(ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid()), ct));
    }

    [SkippableFact]
    public async Task Lost_reply_after_committed_floor_release_cannot_credit_a_second_release()
    {
        await using var fixture = await Fixture.CreateAsync();
        var (connection, table, scope, pin, receipt, ct) = fixture.Pins;
        var committedWithoutReply = new ReviewWorkAdmission(new Store(connection, table, loseReply: true));
        var interrupted = await Assert.ThrowsAsync<IOException>(() =>
            committedWithoutReply.TryReleaseCriticalFloorAsync(scope, receipt, ct));
        Assert.Equal("fixture: commit completed but acknowledgement was lost", interrupted.Message);

        var restartedStore = new Store(connection, table);
        var beforeRetry = Assert.IsType<ReviewWorkBudget>(await restartedStore.ReadAsync(scope, ct));
        Assert.Equal(3L, beforeRetry.Revision);
        Assert.Equal(pin, beforeRetry.CriticalPlan);
        Assert.Equal(default, beforeRetry.CriticalFloor);
        Assert.Equal(new ReviewWorkUnits(1, 3), beforeRetry.Remaining);
        Assert.False(await new ReviewWorkAdmission(restartedStore).TryReleaseCriticalFloorAsync(scope, receipt, ct));
        var afterRetry = Assert.IsType<ReviewWorkBudget>(await restartedStore.ReadAsync(scope, ct));
        Assert.Equal(beforeRetry.Revision, afterRetry.Revision);
        Assert.Equal(beforeRetry.Remaining, afterRetry.Remaining);
    }

    private sealed class Fixture(SqlConnection keeper, CancellationTokenSource deadline,
        (string Connection, string Table, ProjectScopeKey Scope, ReviewCriticalPlanPin Pin,
            ReviewWorkReceipt Receipt, CancellationToken Token) pins) : IAsyncDisposable
    {
        internal (string Connection, string Table, ProjectScopeKey Scope, ReviewCriticalPlanPin Pin,
            ReviewWorkReceipt Receipt, CancellationToken Token) Pins { get; } = pins;

        internal static async Task<Fixture> CreateAsync()
        {
            string? configuration = Environment.GetEnvironmentVariable("ARCHLUCID_REVIEW_RESERVE_TEST_SQL");
            Skip.If(string.IsNullOrEmpty(configuration), "Requires the disposable local SQL fixture.");
            SqlConnectionStringBuilder settings = new(configuration)
            {
                InitialCatalog = "tempdb",
                Pooling = false,
            };
            Assert.Matches(@"^127\.0\.0\.1,[0-9]+$", settings.DataSource);
            var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var ct = deadline.Token;
            var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            var pin = new ReviewCriticalPlanPin(scope, Guid.NewGuid(), "input", "rules");
            var receipt = new ReviewWorkReceipt(pin.InputRevision, pin.RulesRevision, ReviewWorkMode.Exact,
                new(2, 3), new(2, 3), ReviewWorkStop.Completed, true, pin);
            string table = "##ReviewReserve_" + Guid.NewGuid().ToString("N");

            // A keeper owns the uniquely named global temp table; disposing it drops the fixture.
            var keeper = new SqlConnection(settings.ConnectionString);
            try
            {
                await keeper.OpenAsync(ct);
                await using (var setup = keeper.CreateCommand())
                {
                    setup.CommandText = $"""
                        CREATE TABLE {table} (
                            TenantId uniqueidentifier NOT NULL, WorkspaceId uniqueidentifier NOT NULL, ProjectId uniqueidentifier NOT NULL,
                            PlanId uniqueidentifier NOT NULL, InputRevision nvarchar(64) NOT NULL, RulesRevision nvarchar(64) NOT NULL,
                            Revision bigint NOT NULL, Calls int NOT NULL, Milliseconds bigint NOT NULL,
                            FloorCalls int NOT NULL, FloorMilliseconds bigint NOT NULL);
                        INSERT INTO {table} VALUES (@Tenant, @Workspace, @Project, @Plan, N'input', N'rules', 2, 1, 3, 2, 3);
                        """;
                    WithScope(setup, scope);
                    setup.Parameters.AddWithValue("@Plan", pin.PlanId);
                    await setup.ExecuteNonQueryAsync(ct);
                }
                return new(keeper, deadline, (settings.ConnectionString, table, scope, pin, receipt, ct));
            }
            catch
            {
                await keeper.DisposeAsync();
                deadline.Dispose();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            await keeper.DisposeAsync();
            deadline.Dispose();
        }
    }

    private static void WithScope(SqlCommand command, ProjectScopeKey scope)
    {
        command.Parameters.AddWithValue("@Tenant", scope.TenantId);
        command.Parameters.AddWithValue("@Workspace", scope.WorkspaceId);
        command.Parameters.AddWithValue("@Project", scope.ProjectId);
    }

    private sealed class ReadBarrier
    {
        private int _count;
        private readonly TaskCompletionSource _both = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Task WaitAsync(CancellationToken ct)
        {
            if (Interlocked.Increment(ref _count) >= 2)
                _both.TrySetResult();
            return _both.Task.WaitAsync(ct);
        }
    }

    private sealed class Store(string connection, string table, ReadBarrier? barrier = null, bool loseReply = false) : IReviewWorkBudgetStore
    {
        private const string ScopeWhere = "TenantId = @Tenant AND WorkspaceId = @Workspace AND ProjectId = @Project";

        public async Task<ReviewWorkBudget?> ReadAsync(ProjectScopeKey scope, CancellationToken ct)
        {
            ReviewWorkBudget budget;
            await using (var db = new SqlConnection(connection))
            {
                await db.OpenAsync(ct);
                await using var command = db.CreateCommand();
                command.CommandText = $"""
                    SELECT Revision, Calls, Milliseconds, FloorCalls, FloorMilliseconds, PlanId, InputRevision, RulesRevision
                    FROM {table} WHERE {ScopeWhere}
                    """;
                WithScope(command, scope);
                await using var row = await command.ExecuteReaderAsync(ct);
                if (!await row.ReadAsync(ct))
                    return null;

                budget = new(row.GetInt64(0), new(row.GetInt32(1), row.GetInt64(2)),
                    new(row.GetInt32(3), row.GetInt64(4)), new Dictionary<Guid, ReviewWorkReservation>(),
                    new(scope, row.GetGuid(5), row.GetString(6), row.GetString(7)));
            }
            if (barrier is not null && budget.Revision == 2)
                await barrier.WaitAsync(ct);
            return budget;
        }

        public async Task<bool> TryWriteAsync(ProjectScopeKey scope, long expectedRevision, ReviewWorkBudget replacement)
        {
            // This deliberately implements only the pinned floor-release transition.
            Assert.Empty(replacement.Active);
            Assert.Equal(default, replacement.CriticalFloor);
            await using var db = new SqlConnection(connection);
            await db.OpenAsync();
            await using var command = db.CreateCommand();
            command.CommandTimeout = 10;
            command.CommandText = $"""
                UPDATE {table} SET FloorCalls = 0, FloorMilliseconds = 0, Revision = @Next
                WHERE {ScopeWhere} AND Revision = @Previous
                  AND Calls = @Calls AND Milliseconds = @Milliseconds AND PlanId = @Plan
                """;
            WithScope(command, scope);
            command.Parameters.AddWithValue("@Next", replacement.Revision);
            command.Parameters.AddWithValue("@Previous", expectedRevision);
            command.Parameters.AddWithValue("@Calls", replacement.Remaining.AzureCalls);
            command.Parameters.AddWithValue("@Milliseconds", replacement.Remaining.WorkerMilliseconds);
            command.Parameters.AddWithValue("@Plan", replacement.CriticalPlan!.PlanId);
            bool committed = await command.ExecuteNonQueryAsync() == 1;
            if (committed && loseReply)
                throw new IOException("fixture: commit completed but acknowledgement was lost");

            return committed;
        }
    }
}
