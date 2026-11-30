using ArchLucid.Contracts.Common;

namespace ArchLucid.Contracts.Tests.Common;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class StoredUtcTimestampTests
{
    [Theory]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    public void Normalize_preserves_utc_and_converts_only_explicit_local_time(DateTimeKind kind)
    {
        DateTime input = new(2026, 11, 28, 12, 0, 0, kind);
        DateTime expected = kind == DateTimeKind.Local ? input.ToUniversalTime() : new DateTime(input.Ticks, DateTimeKind.Utc);

        DateTime actual = StoredUtcTimestamp.Normalize(input);

        Assert.Equal(DateTimeKind.Utc, actual.Kind);
        Assert.Equal(expected, actual);
    }
}
