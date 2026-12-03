using ArchLucid.Application.ExecDigest;

using FluentAssertions;

namespace ArchLucid.Application.Tests.ExecDigest;

[Trait("Category", "Unit")]
public sealed class ExecDigestIsoWeekRangeTests
{
    [Fact]
    public void Parse_returns_monday_start_and_seven_day_window()
    {
        (DateTime startUtc, DateTime endUtc) = ExecDigestIsoWeekRange.Parse("2026-W33");

        startUtc.Should().Be(new DateTime(2026, 8, 10, 0, 0, 0, DateTimeKind.Utc));
        endUtc.Should().Be(startUtc.AddDays(7));
    }

    [Fact]
    public void Parse_rejects_week_53_in_a_52_week_year()
    {
        // 2025 started on Wednesday and was not a leap year.
        Action act = () => ExecDigestIsoWeekRange.Parse("2025-W53");

        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Parse_keeps_a_valid_week_53_across_the_year_boundary()
    {
        // 2026 started on Thursday. December 28 is the Monday of ISO week 53.
        (DateTime startUtc, DateTime endUtc) = ExecDigestIsoWeekRange.Parse("2026-W53");

        startUtc.Should().Be(new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc));
        endUtc.Should().Be(new DateTime(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Parse_throws_when_iso_week_key_contains_form_feed()
    {
        Action act = () => ExecDigestIsoWeekRange.Parse("2026-W33\fextra");

        act.Should().Throw<ArgumentException>()
            .WithParameterName("isoWeekIdempotencyKey");
    }

    [Fact]
    public void Parse_throws_when_iso_week_key_contains_vertical_tab()
    {
        Action act = () => ExecDigestIsoWeekRange.Parse("2026-W33\u000Bextra");

        act.Should().Throw<ArgumentException>()
            .WithParameterName("isoWeekIdempotencyKey");
    }
}
