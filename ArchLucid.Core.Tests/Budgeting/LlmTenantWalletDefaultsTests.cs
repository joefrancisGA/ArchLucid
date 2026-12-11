using ArchLucid.Core.Budgeting;
using ArchLucid.Core.Llm;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Budgeting;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class LlmTenantWalletDefaultsTests
{
    [Fact]
    public void ApplyOverageMarkup_returns_zero_for_non_positive_estimates()
    {
        LlmTenantWalletDefaults.ApplyOverageMarkup(0m).Should().Be(0m);
        LlmTenantWalletDefaults.ApplyOverageMarkup(-5m).Should().Be(0m);
    }

    [Fact]
    public void ApplyOverageMarkup_applies_one_point_four_times_estimated_usd()
    {
        LlmTenantWalletDefaults.ApplyOverageMarkup(40m).Should().Be(56m);
        LlmTenantWalletDefaults.ApplyOverageMarkup(25m).Should().Be(35m);
    }

    [Fact]
    public void ApplyOverageMarkup_bills_one_cent_when_positive_estimate_rounds_to_zero()
    {
        // LlmCostEstimator: tokens * USD per million / 1_000_000. GPT-6.1 Terra short-context rates are $1 / $5.
        // 200 prompt + 20 completion is $0.0003; 1.4× rounds to $0.00 on a DECIMAL(10,2) wallet.
        decimal actualUsd = (200m * Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens
            + 20m * Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens) / 1_000_000m;

        LlmTenantWalletDefaults.ApplyOverageMarkup(actualUsd).Should().Be(0.01m);
    }

    [Fact]
    public void ApplyOverageMarkup_rounds_a_half_cent_up()
    {
        // $0.075 × 1.4 = $0.105. Banker's rounding would debit $0.10.
        LlmTenantWalletDefaults.ApplyOverageMarkup(0.075m).Should().Be(0.11m);
    }
}
