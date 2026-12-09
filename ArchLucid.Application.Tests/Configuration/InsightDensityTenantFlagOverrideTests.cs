using ArchLucid.Application.Configuration;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Configuration;

[Trait("Category", "Unit")]
public sealed class InsightDensityTenantFlagOverrideTests
{
    [Fact]
    public void Absent_means_not_overridden_with_default_value_false()
    {
        InsightDensityTenantFlagOverride absent = InsightDensityTenantFlagOverride.Absent;

        absent.IsOverridden.Should().BeFalse();
        absent.Value.Should().BeFalse();
    }

    [Fact]
    public void Overridden_true_differs_from_absent_for_Real_mode_resolution()
    {
        bool realModeWithAbsent = InsightDensityGateEffectiveOptionsMerger.ResolveRealModeFlag(
            InsightDensityTenantFlagOverride.Absent,
            isRealExecutionMode: true);

        bool realModeWithStoredTrue = InsightDensityGateEffectiveOptionsMerger.ResolveRealModeFlag(
            new InsightDensityTenantFlagOverride(IsOverridden: true, Value: true),
            isRealExecutionMode: true);

        realModeWithAbsent.Should().BeTrue();
        realModeWithStoredTrue.Should().BeTrue();
    }

    [Fact]
    public void Overridden_false_opts_out_in_Real_mode()
    {
        bool effective = InsightDensityGateEffectiveOptionsMerger.ResolveRealModeFlag(
            new InsightDensityTenantFlagOverride(IsOverridden: true, Value: false),
            isRealExecutionMode: true);

        effective.Should().BeFalse();
    }
}