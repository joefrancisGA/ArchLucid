using ArchLucid.Core.Configuration;

using FluentAssertions;

using Microsoft.Extensions.Options;

namespace ArchLucid.Core.Tests.Configuration;

[Trait("Suite", "Configuration")]
public sealed class AgentOutputQualityGateOptionsValidatorTests
{
    private readonly AgentOutputQualityGateOptionsValidator _sut = new();

    [Fact]
    public void Validate_pilot_strict_without_agent_result_faithfulness_floor_fails()
    {
        AgentOutputQualityGateOptions options = new()
        {
            Mode = AgentOutputQualityGateMode.PilotStrict,
            PilotStrictMinAgentResultFaithfulnessSupportRatio = null,
        };

        ValidateOptionsResult r = _sut.Validate(Options.DefaultName, options);

        r.Failed.Should().BeTrue();
        r.Failures.Should().ContainSingle();
        r.Failures.Should().Contain(f => f.Contains("PilotStrictMinAgentResultFaithfulnessSupportRatio", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_pilot_strict_with_floor_succeeds()
    {
        AgentOutputQualityGateOptions options = new()
        {
            Mode = AgentOutputQualityGateMode.PilotStrict,
            PilotStrictMinAgentResultFaithfulnessSupportRatio = 0.7,
            PilotStrictMinFaithfulnessSupportRatio = 0.6,
            PilotStrictMinEvidenceRefCount = 2,
        };

        ValidateOptionsResult r = _sut.Validate(Options.DefaultName, options);

        r.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_pilot_strict_without_aggregate_faithfulness_floor_fails()
    {
        AgentOutputQualityGateOptions options = new()
        {
            Mode = AgentOutputQualityGateMode.PilotStrict,
            PilotStrictMinAgentResultFaithfulnessSupportRatio = 0.7,
            PilotStrictMinFaithfulnessSupportRatio = null,
        };

        ValidateOptionsResult r = _sut.Validate(Options.DefaultName, options);

        r.Failed.Should().BeTrue();
        r.Failures.Should().Contain(f => f.Contains("PilotStrictMinFaithfulnessSupportRatio", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void Validate_pilot_strict_rejects_invalid_agent_result_faithfulness_ratio(double floor)
    {
        AgentOutputQualityGateOptions options = new()
        {
            Mode = AgentOutputQualityGateMode.PilotStrict,
            PilotStrictMinAgentResultFaithfulnessSupportRatio = floor,
            PilotStrictMinFaithfulnessSupportRatio = 0.6,
        };

        ValidateOptionsResult result = _sut.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        Assert.Contains(nameof(options.PilotStrictMinAgentResultFaithfulnessSupportRatio),
            Assert.Single(result.Failures));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(1.1)]
    public void Validate_pilot_strict_rejects_invalid_aggregate_faithfulness_ratio(double floor)
    {
        AgentOutputQualityGateOptions options = new()
        {
            Mode = AgentOutputQualityGateMode.PilotStrict,
            PilotStrictMinAgentResultFaithfulnessSupportRatio = 0.7,
            PilotStrictMinFaithfulnessSupportRatio = floor,
        };

        ValidateOptionsResult result = _sut.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        Assert.Contains(nameof(options.PilotStrictMinFaithfulnessSupportRatio),
            Assert.Single(result.Failures));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void Validate_pilot_strict_preserves_valid_trace_ratio_boundaries(double floor)
    {
        AgentOutputQualityGateOptions options = new()
        {
            Mode = AgentOutputQualityGateMode.PilotStrict,
            PilotStrictMinAgentResultFaithfulnessSupportRatio = floor,
            PilotStrictMinFaithfulnessSupportRatio = 1.0,
        };

        Assert.True(_sut.Validate(Options.DefaultName, options).Succeeded);
    }

    [Fact]
    public void Validate_warn_only_with_null_agent_result_faithfulness_succeeds()
    {
        AgentOutputQualityGateOptions options = new()
        {
            Mode = AgentOutputQualityGateMode.WarnOnly,
            PilotStrictMinAgentResultFaithfulnessSupportRatio = null,
        };

        ValidateOptionsResult r = _sut.Validate(Options.DefaultName, options);

        r.Succeeded.Should().BeTrue();
    }
}
