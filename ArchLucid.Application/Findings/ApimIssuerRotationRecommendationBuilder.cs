using ArchLucid.ArtifactSynthesis.Classifiers;

namespace ArchLucid.Application.Findings;

/// <summary>Issuer-level rotation recommendations for API Management inline named values (names only).</summary>
internal static class ApimIssuerRotationRecommendationBuilder
{
    internal static IReadOnlyList<string> ForFinding(InventorySecurityBaselineFinding gap)
    {
        if (!string.Equals(gap.ControlFamily, "api-management-credential-posture", StringComparison.Ordinal)
            || gap.InlineNamedValueNames is not { Count: > 0 } names)
        {
            return [];
        }

        return Build(names);
    }

    private static IReadOnlyList<string> Build(IReadOnlyList<string> inlineNamedValueNames)
    {
        List<string> actions = [];

        foreach (string name in inlineNamedValueNames)
        {
            if (string.IsNullOrWhiteSpace(name))
                continue;

            actions.Add(
                $"Rotate issuer credentials for API Management named value '{name.Trim()}' and migrate binding to a Key Vault reference.");
        }

        return actions;
    }
}