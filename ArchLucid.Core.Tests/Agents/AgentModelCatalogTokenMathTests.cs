using ArchLucid.Contracts.Common;
using ArchLucid.Core.Agents;
using ArchLucid.Core.Llm;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class AgentModelCatalogTokenMathTests
{
    [Fact]
    public void EstimateTokensFromCharCount_uses_catalog_chars_per_token()
    {
        AgentModelAliasRegistryEntry entry = new()
        {
            AliasId = AgentModelAliasIds.StandardGeneral,
            ProviderConnectionKind = AgentModelAliasProviderKinds.ArchLucidManagedAzureOpenAi,
            DeploymentName = Gpt56AzureOpenAiModels.TerraDeploymentName,
            CapabilityTags = [],
            ApprovedTaskTypes = [],
            CharsPerToken = 2,
        };

        AgentModelCatalogTokenMath.EstimateTokensFromCharCount(9, entry).Should().Be(5);
    }

    [Fact]
    public void EstimateTokensFromCharCount_uses_the_four_character_fallback_without_a_catalog_entry()
    {
        // Nine characters require three tokens at four characters per token, rounded up.
        AgentModelCatalogTokenMath.EstimateTokensFromCharCount(9, entry: null).Should().Be(3);
    }

    [Fact]
    public void ResolveUsdRatesForTier_matches_gpt61_terra_list_prices_for_standard()
    {
        (decimal input, decimal output, decimal reasoning) =
            AgentModelCatalogPricingDefaults.ResolveUsdRatesForTier(LlmModelTier.Standard);

        input.Should().Be(Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens);
        output.Should().Be(Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens);
        reasoning.Should().Be(Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens);
    }

    [Fact]
    public void ResolveUsdRatesForTier_keeps_economy_on_luna_and_premium_on_sol()
    {
        (decimal economyInput, decimal economyOutput, _) =
            AgentModelCatalogPricingDefaults.ResolveUsdRatesForTier(LlmModelTier.Economy);

        (decimal premiumInput, decimal premiumOutput, _) =
            AgentModelCatalogPricingDefaults.ResolveUsdRatesForTier(LlmModelTier.Premium);

        economyInput.Should().Be(Gpt56AzureOpenAiModels.LunaInputUsdPerMillionTokens);
        economyOutput.Should().Be(Gpt56AzureOpenAiModels.LunaOutputUsdPerMillionTokens);
        premiumInput.Should().Be(Gpt56AzureOpenAiModels.SolInputUsdPerMillionTokens);
        premiumOutput.Should().Be(Gpt56AzureOpenAiModels.SolOutputUsdPerMillionTokens);
    }
}
