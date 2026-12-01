using ArchLucid.Core.Agents;
using ArchLucid.Core.Configuration;

using FluentAssertions;

using Microsoft.Extensions.Options;

namespace ArchLucid.Core.Tests.Configuration;

[Trait("Suite", "Configuration")]
public sealed class LlmCostEstimationEffectiveRatesTests
{
    [Fact]
    public void TryResolve_negative_persisted_override_falls_back_to_global_rates()
    {
        LlmCostEstimationOptions options = new()
        {
            InputUsdPerMillionTokens = 3m,
            OutputUsdPerMillionTokens = 15m,
        };

        bool ok = LlmCostEstimationEffectiveRates.TryResolve(
            options,
            new FixedUsdRateOverride(-1m, 20m),
            deploymentLabel: null,
            out decimal inputRate,
            out decimal outputRate,
            out _);

        ok.Should().BeTrue();
        inputRate.Should().Be(3m);
        outputRate.Should().Be(20m);
    }

    [Fact]
    public void TryResolve_negative_global_rate_falls_back_to_hardcoded_defaults()
    {
        LlmCostEstimationOptions options = new()
        {
            InputUsdPerMillionTokens = -1.5m,
            OutputUsdPerMillionTokens = 15m,
        };

        bool ok = LlmCostEstimationEffectiveRates.TryResolve(
            options,
            NoOpLlmCostEstimationUsdRateOverride.Instance,
            deploymentLabel: null,
            out decimal inputRate,
            out decimal outputRate,
            out _);

        ok.Should().BeTrue();
        inputRate.Should().Be(LlmCostEstimationEffectiveRates.DefaultInputUsdPerMillionTokens);
        outputRate.Should().Be(15m);
    }

    [Fact]
    public void TryResolve_negative_deployment_rate_is_ignored_in_favor_of_global_rate()
    {
        LlmCostEstimationOptions options = new()
        {
            InputUsdPerMillionTokens = 3m,
            OutputUsdPerMillionTokens = 15m,
            Deployments = new Dictionary<string, LlmDeploymentUsdRates>(StringComparer.OrdinalIgnoreCase)
            {
                ["dep-a"] = new LlmDeploymentUsdRates { InputUsdPerMillionTokens = -5m },
            },
        };

        bool ok = LlmCostEstimationEffectiveRates.TryResolve(
            options,
            NoOpLlmCostEstimationUsdRateOverride.Instance,
            "dep-a",
            out decimal inputRate,
            out _,
            out _);

        ok.Should().BeTrue();
        inputRate.Should().Be(3m);
    }

    [Fact]
    public void TryResolve_uses_deployment_overlay_when_deployments_key_has_bounding_whitespace()
    {
        LlmCostEstimationOptions options = new()
        {
            InputUsdPerMillionTokens = 3m,
            OutputUsdPerMillionTokens = 15m,
            Deployments = new Dictionary<string, LlmDeploymentUsdRates>(StringComparer.OrdinalIgnoreCase)
            {
                ["  dep-a  "] = new LlmDeploymentUsdRates { InputUsdPerMillionTokens = 9m },
            },
        };

        new LlmCostEstimationOptionsNormalizePostConfigure().PostConfigure(Options.DefaultName, options);

        bool ok = LlmCostEstimationEffectiveRates.TryResolve(
            options,
            NoOpLlmCostEstimationUsdRateOverride.Instance,
            "dep-a",
            out decimal inputRate,
            out _,
            out _);

        ok.Should().BeTrue();
        inputRate.Should().Be(9m);
    }

    [Theory]
    [InlineData(0, 0, 25)]
    [InlineData(7, 0, 7)]
    [InlineData(7, 9, 9)]
    public void TryResolve_reasoning_fallback_uses_effective_output_rate_for_deployment(
        int globalReasoningRate,
        int deploymentReasoningRate,
        int expectedReasoningRate)
    {
        LlmCostEstimationOptions options = new()
        {
            OutputUsdPerMillionTokens = 15m,
            ReasoningUsdPerMillionTokens = globalReasoningRate,
            Deployments =
            {
                ["dep-a"] = new LlmDeploymentUsdRates
                {
                    OutputUsdPerMillionTokens = 25m,
                    ReasoningUsdPerMillionTokens = deploymentReasoningRate,
                },
            },
        };

        Assert.True(LlmCostEstimationEffectiveRates.TryResolve(
            options,
            new FixedUsdRateOverride(2m, 20m),
            "dep-a",
            out _,
            out decimal outputRate,
            out decimal reasoningRate));

        Assert.Equal(25m, outputRate);
        Assert.Equal((decimal)expectedReasoningRate, reasoningRate);
    }

    [Theory]
    [InlineData(0, null, 30)]
    [InlineData(7, null, 7)]
    [InlineData(7, 11, 11)]
    public void TryResolve_reasoning_fallback_uses_effective_output_rate_for_catalog_entry(
        int globalReasoningRate,
        int? catalogReasoningRate,
        int expectedReasoningRate)
    {
        LlmCostEstimationOptions options = new()
        {
            OutputUsdPerMillionTokens = 15m,
            ReasoningUsdPerMillionTokens = globalReasoningRate,
        };
        AgentModelAliasRegistryEntry catalogEntry = new()
        {
            AliasId = "model-a",
            ProviderConnectionKind = "ManagedAzureOpenAi",
            DeploymentName = "dep-a",
            CapabilityTags = [],
            ApprovedTaskTypes = [],
            OutputUsdPerMillionTokens = 30m,
            ReasoningUsdPerMillionTokens = catalogReasoningRate,
        };

        Assert.True(LlmCostEstimationEffectiveRates.TryResolve(
            options,
            new FixedUsdRateOverride(2m, 20m),
            "dep-a",
            out _,
            out decimal outputRate,
            out decimal reasoningRate,
            catalogEntry));

        Assert.Equal(30m, outputRate);
        Assert.Equal((decimal)expectedReasoningRate, reasoningRate);
    }

    private sealed class FixedUsdRateOverride(decimal input, decimal output) : ILlmCostEstimationUsdRateOverride
    {
        public bool TryGetUsdPerMillionRates(out decimal inputUsdPerMillionTokens, out decimal outputUsdPerMillionTokens)
        {
            inputUsdPerMillionTokens = input;
            outputUsdPerMillionTokens = output;

            return true;
        }
    }
}
