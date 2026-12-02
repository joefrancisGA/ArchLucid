using System.Reflection;

using ArchLucid.Persistence.Concurrency;
using ArchLucid.Persistence.Connections;

namespace ArchLucid.Persistence.Tests.Concurrency;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SqlSessionDistributedCreateRunIdempotencyLockTimeoutTests
{
    [Theory]
    [InlineData(0, SqlCommandTimeouts.StandardSeconds)]
    [InlineData(1, 121)]
    [InlineData(1_000, 121)]
    [InlineData(1_001, 122)]
    [InlineData(3_600_000, 3_720)]
    [InlineData(int.MaxValue, 7_200)]
    public void Sql_command_budget_is_finite_and_respects_rounding_and_ceiling(int lockWaitMs, int expectedSeconds)
    {
        MethodInfo? timeout = typeof(SqlSessionDistributedCreateRunIdempotencyLock).GetMethod(
            "SqlCommandTimeoutSecondsForLockWait", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(timeout);

        object? actual = timeout.Invoke(null, [lockWaitMs]);

        Assert.Equal(expectedSeconds, Assert.IsType<int>(actual));
    }
}
