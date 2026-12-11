namespace ArchLucid.Core.Llm;

/// <summary>
///     Foundry identifiers and Global Standard list prices for GPT-6.1 Terra, the Standard tier.
///     Prices are USD per 1M tokens from the Microsoft Foundry GPT-6.1 Terra announcement.
///     Re-verify against the pricing page before budgeting.
/// </summary>
public static class Gpt61AzureOpenAiModels
{
    public const string TerraDeploymentName = "gpt-6.1-terra";

    /// <summary>Foundry model version for the generally available build.</summary>
    public const string ModelVersion = "2026-10-26";

    /// <summary>
    ///     Short-context input price. LlmCostEstimationOptions stores one rate pair per deployment, so the
    ///     estimator binds this band. Foundry charges the long-context rates below once a request crosses
    ///     its long-context input threshold; this type does not switch rates by token count.
    /// </summary>
    public const decimal TerraShortContextInputUsdPerMillionTokens = 1.00m;

    public const decimal TerraShortContextOutputUsdPerMillionTokens = 5.00m;

    public const decimal TerraLongContextInputUsdPerMillionTokens = 2.00m;

    public const decimal TerraLongContextOutputUsdPerMillionTokens = 7.50m;

    /// <summary>Estimator rate for the Standard tier. Matches the short-context list price.</summary>
    public const decimal TerraInputUsdPerMillionTokens = TerraShortContextInputUsdPerMillionTokens;

    /// <summary>Estimator rate for the Standard tier. Matches the short-context list price.</summary>
    public const decimal TerraOutputUsdPerMillionTokens = TerraShortContextOutputUsdPerMillionTokens;
}
