namespace ArchLucid.Core.Llm;

/// <summary>
///     Canonical GPT-5.6 family deployment labels, Foundry model ids, and Global Standard list prices
///     for Azure OpenAI. Prices are USD per 1M tokens (short context) from the Microsoft Foundry
///     GPT-5.6 announcement — re-verify against the pricing page before budgeting.
/// </summary>
public static class Gpt56AzureOpenAiModels
{
    public const string LunaDeploymentName = "gpt-5.6-luna";

    /// <summary>
    ///     GPT-5.6 Terra deployment label. The Standard tier now binds to
    ///     <see cref="Gpt61AzureOpenAiModels.TerraDeploymentName" />. These rates remain so a deployment
    ///     that is still named <c>gpt-5.6-terra</c> is not priced as GPT-6.1 Terra.
    /// </summary>
    public const string TerraDeploymentName = "gpt-5.6-terra";

    /// <summary>
    ///     Azure portal deployment resource label for golden-cohort / CI live invokes (see
    ///     <c>tests/golden-cohort/budget.config.json</c> <c>deploymentName</c>). Distinct from
    ///     <see cref="TerraDeploymentName"/> model SKU naming when operators use a custom deploy label.
    /// </summary>
    public const string GoldenCohortDeploymentName = "archlucid-golden-cohort";

    public const string SolDeploymentName = "gpt-5.6-sol";

    /// <summary>Foundry model version shared by Luna, Terra, and Sol GA builds.</summary>
    public const string ModelVersion = "2026-07-09";

    public const decimal LunaInputUsdPerMillionTokens = 1.00m;

    public const decimal LunaOutputUsdPerMillionTokens = 6.00m;

    public const decimal TerraInputUsdPerMillionTokens = 2.50m;

    public const decimal TerraOutputUsdPerMillionTokens = 15.00m;

    public const decimal SolInputUsdPerMillionTokens = 5.00m;

    public const decimal SolOutputUsdPerMillionTokens = 30.00m;
}
