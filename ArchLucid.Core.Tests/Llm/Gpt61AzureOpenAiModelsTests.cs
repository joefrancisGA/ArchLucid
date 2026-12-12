using ArchLucid.Core.Configuration;
using ArchLucid.Core.Llm;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Llm;

[Trait("Suite", "Core")]
public sealed class Gpt61AzureOpenAiModelsTests
{
    [Fact]
    public void Terra_identity_matches_the_Foundry_catalog()
    {
        Gpt61AzureOpenAiModels.TerraDeploymentName.Should().Be("gpt-6.1-terra");
        Gpt61AzureOpenAiModels.ModelVersion.Should().Be("2026-10-26");
    }

    [Fact]
    public void Estimator_uses_short_context_rates_and_long_context_stays_higher()
    {
        Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens
            .Should()
            .Be(Gpt61AzureOpenAiModels.TerraShortContextInputUsdPerMillionTokens);

        Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens
            .Should()
            .Be(Gpt61AzureOpenAiModels.TerraShortContextOutputUsdPerMillionTokens);

        Gpt61AzureOpenAiModels.TerraShortContextInputUsdPerMillionTokens
            .Should()
            .Be(1.00m);

        Gpt61AzureOpenAiModels.TerraShortContextOutputUsdPerMillionTokens
            .Should()
            .Be(5.00m);

        Gpt61AzureOpenAiModels.TerraLongContextInputUsdPerMillionTokens
            .Should()
            .BeGreaterThan(Gpt61AzureOpenAiModels.TerraShortContextInputUsdPerMillionTokens);

        Gpt61AzureOpenAiModels.TerraLongContextOutputUsdPerMillionTokens
            .Should()
            .BeGreaterThan(Gpt61AzureOpenAiModels.TerraShortContextOutputUsdPerMillionTokens);

        Gpt61AzureOpenAiModels.TerraLongContextInputUsdPerMillionTokens.Should().Be(2.00m);
        Gpt61AzureOpenAiModels.TerraLongContextOutputUsdPerMillionTokens.Should().Be(7.50m);
    }

    [Fact]
    public void Short_context_list_price_is_below_the_gpt56_terra_rates_kept_for_old_deployments()
    {
        Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens
            .Should()
            .BeLessThan(Gpt56AzureOpenAiModels.TerraInputUsdPerMillionTokens);

        Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens
            .Should()
            .BeLessThan(Gpt56AzureOpenAiModels.TerraOutputUsdPerMillionTokens);
    }

    [Fact]
    public void Default_cost_options_follow_gpt61_terra_short_context()
    {
        LlmCostEstimationOptions options = new();

        options.InputUsdPerMillionTokens.Should().Be(Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens);
        options.OutputUsdPerMillionTokens.Should().Be(Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens);
    }

    [Fact]
    public void TryResolve_keeps_a_gpt56_terra_deployment_on_its_own_rates()
    {
        LlmCostEstimationOptions options = new()
        {
            Deployments = new Dictionary<string, LlmDeploymentUsdRates>(StringComparer.OrdinalIgnoreCase)
            {
                [Gpt61AzureOpenAiModels.TerraDeploymentName] = new LlmDeploymentUsdRates
                {
                    InputUsdPerMillionTokens = Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens,
                    OutputUsdPerMillionTokens = Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens,
                },
                [Gpt56AzureOpenAiModels.TerraDeploymentName] = new LlmDeploymentUsdRates
                {
                    InputUsdPerMillionTokens = Gpt56AzureOpenAiModels.TerraInputUsdPerMillionTokens,
                    OutputUsdPerMillionTokens = Gpt56AzureOpenAiModels.TerraOutputUsdPerMillionTokens,
                },
            },
        };

        bool currentOk = LlmCostEstimationEffectiveRates.TryResolve(
            options,
            NoOpLlmCostEstimationUsdRateOverride.Instance,
            Gpt61AzureOpenAiModels.TerraDeploymentName,
            out decimal currentInput,
            out decimal currentOutput,
            out _);

        bool previousOk = LlmCostEstimationEffectiveRates.TryResolve(
            options,
            NoOpLlmCostEstimationUsdRateOverride.Instance,
            Gpt56AzureOpenAiModels.TerraDeploymentName,
            out decimal previousInput,
            out decimal previousOutput,
            out _);

        currentOk.Should().BeTrue();
        previousOk.Should().BeTrue();
        currentInput.Should().Be(1.00m);
        currentOutput.Should().Be(5.00m);
        previousInput.Should().Be(Gpt56AzureOpenAiModels.TerraInputUsdPerMillionTokens);
        previousOutput.Should().Be(Gpt56AzureOpenAiModels.TerraOutputUsdPerMillionTokens);
    }
}
