using ArchLucid.Application.Configuration;
using ArchLucid.Core.DevTesting;
using ArchLucid.Core.Findings;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Configuration;

[Trait("Category", "Unit")]
public sealed class InsightDensityGateEffectiveOptionsMergerTests
{
    [Theory]
    [InlineData("Real", true)]
    [InlineData("real", true)]
    [InlineData("Simulator", false)]
    [InlineData("Offline", false)]
    public void IsRealExecutionMode_matches_real_header_case_insensitively(string mode, bool expected)
    {
        bool isReal = InsightDensityGateEffectiveOptionsMerger.IsRealExecutionMode(mode);

        isReal.Should().Be(expected);
    }

    [Fact]
    public void ResolveRealModeFlag_returns_false_in_simulator_even_when_tenant_stored_true()
    {
        bool effective = InsightDensityGateEffectiveOptionsMerger.ResolveRealModeFlag(
            new InsightDensityTenantFlagOverride(IsOverridden: true, Value: true),
            isRealExecutionMode: false);

        effective.Should().BeFalse();
    }

    [Fact]
    public void ResolveRealModeFlag_defaults_on_in_real_mode_without_override()
    {
        bool effective = InsightDensityGateEffectiveOptionsMerger.ResolveRealModeFlag(
            InsightDensityTenantFlagOverride.Absent,
            isRealExecutionMode: true);

        effective.Should().BeTrue();
    }

    [Fact]
    public void ResolveRealModeFlag_honours_tenant_opt_out_in_real_mode()
    {
        bool effective = InsightDensityGateEffectiveOptionsMerger.ResolveRealModeFlag(
            new InsightDensityTenantFlagOverride(IsOverridden: true, Value: false),
            isRealExecutionMode: true);

        effective.Should().BeFalse();
    }

    [Fact]
    public void ResolveEnableLlmJudge_matches_RealModeFlag_semantics()
    {
        InsightDensityGateEffectiveOptionsMerger.ResolveEnableLlmJudge(
                isOverridden: false,
                tenantValue: false,
                isRealExecutionMode: true)
            .Should()
            .BeTrue();

        InsightDensityGateEffectiveOptionsMerger.ResolveEnableLlmJudge(
                isOverridden: true,
                tenantValue: false,
                isRealExecutionMode: true)
            .Should()
            .BeFalse();
    }

    [Fact]
    public void ApplyExecutionModePolicy_turns_real_mode_flags_on_without_tenant_overrides()
    {
        InsightDensityGateOptions effective = new();
        InsightDensityTenantFlagOverrides tenantOverrides = InsightDensityTenantFlagOverrides.None;

        InsightDensityGateEffectiveOptionsMerger.ApplyExecutionModePolicy(
            effective,
            isRealExecutionMode: true,
            tenantOverrides);

        effective.EnableLlmJudge.Should().BeTrue();
        effective.EnableLlmJudgeForEngineFindings.Should().BeTrue();
        effective.EnableInsightGenerator.Should().BeTrue();
        effective.PreferHighNoveltyEngines.Should().BeTrue();
        effective.PreferHighVerificationEngines.Should().BeTrue();
        effective.EnableProseAssumptionExtraction.Should().BeTrue();
    }

    [Fact]
    public void ApplyExecutionModePolicy_throws_when_effective_options_null()
    {
        Action act = () => InsightDensityGateEffectiveOptionsMerger.ApplyExecutionModePolicy(
            null!,
            isRealExecutionMode: true,
            InsightDensityTenantFlagOverrides.None);

        act.Should().Throw<ArgumentNullException>().WithParameterName("effective");
    }
}