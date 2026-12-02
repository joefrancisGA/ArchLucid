using System.Reflection;

using ArchLucid.Persistence.Coordination.Diagnostics;

namespace ArchLucid.Persistence.Tests.Coordination.Diagnostics;

[Trait("Category", "Unit")]
public sealed class DapperOutboxOperationalMetricsReaderTests
{
    [Fact]
    public void AgeSeconds_uses_utc_wall_time_for_sql_timestamps_with_no_kind()
    {
        DateTime oldest = new(2026, 1, 2, 12, 0, 0, DateTimeKind.Unspecified);
        DateTime now = new(2026, 1, 2, 12, 1, 30, DateTimeKind.Utc);

        Assert.Equal(90d, CalculateAge(oldest, now));
    }

    [Fact]
    public void AgeSeconds_clamps_future_and_missing_timestamps()
    {
        DateTime now = new(2026, 1, 2, 12, 1, 30, DateTimeKind.Utc);

        Assert.Equal(0d, CalculateAge(null, now));
        Assert.Equal(0d, CalculateAge(now.AddSeconds(10), now));
        Assert.Equal(90d, CalculateAge(now.AddSeconds(-90), now));
    }

    private static double CalculateAge(DateTime? oldest, DateTime now)
    {
        MethodInfo? age = typeof(DapperOutboxOperationalMetricsReader).GetMethod(
            "AgeSeconds", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(age);

        return Assert.IsType<double>(age.Invoke(null, [oldest, now]));
    }
}
