using ArchLucid.Persistence.Budgeting;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Budgeting;

[Trait("Category", "Unit")]
public sealed class LlmTenantBudgetPeriodCoreTests
{
    [Fact]
    public void FormatUtcYearMonth_round_trips_through_ParseUtcYearMonth()
    {
        string key = LlmTenantBudgetPeriodCore.FormatUtcYearMonth(2026, 3);

        LlmTenantBudgetPeriodCore.ParseUtcYearMonth(key).Should().Be((2026, 3));
    }

    [Fact]
    public void IsMonthlyHardCapBlocked_when_sum_exceeds_cap_returns_true()
    {
        LlmTenantBudgetPeriodCore.IsMonthlyHardCapBlocked(90, 5, 10, 100).Should().BeTrue();
    }

    [Fact]
    public void IsMonthlyHardCapBlocked_when_sum_equals_cap_returns_false()
    {
        LlmTenantBudgetPeriodCore.IsMonthlyHardCapBlocked(90, 5, 5, 100).Should().BeFalse();
    }

    [Fact]
    public void ResolveMonthlyPeriodKeyMismatch_flags_wrong_year_month()
    {
        (bool mismatch, string expectedKey) =
            LlmTenantBudgetPeriodCore.ResolveMonthlyPeriodKeyMismatch("2025-12", 2026, 3);

        mismatch.Should().BeTrue();
        expectedKey.Should().Be("2026-03");
    }

    [Fact]
    public void ResolveMonthlyPeriodKeyMismatch_when_key_matches_expected_returns_no_mismatch()
    {
        (bool mismatch, string expectedKey) =
            LlmTenantBudgetPeriodCore.ResolveMonthlyPeriodKeyMismatch("2026-03", 2026, 3);

        mismatch.Should().BeFalse();
        expectedKey.Should().Be("2026-03");
    }
}