namespace ArchLucid.Contracts.Agents;

public sealed class PromptVariantAbHarnessRecommendation
{
    public string PromptTemplateName
    {
        get;
        init;
    } = string.Empty;

    public string VariantKey
    {
        get;
        init;
    } = string.Empty;

    public double MeanSemanticScore
    {
        get;
        init;
    }

    public string Recommendation
    {
        get;
        init;
    } = string.Empty;
}