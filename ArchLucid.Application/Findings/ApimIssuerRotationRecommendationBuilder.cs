using ArchLucid.ArtifactSynthesis.Classifiers;
using ArchLucid.Core.Diagnostics;

namespace ArchLucid.Application.Findings;

/// <summary>Issuer-level rotation recommendations for API Management inline named values (names only).</summary>
internal static class ApimIssuerRotationRecommendationBuilder
{
    /// <summary>Bound display length so audit/UI text cannot balloon from a hostile named-value label.</summary>
    internal const int MaxDisplayNameLength = 128;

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
        HashSet<string> seenDisplayNames = new(StringComparer.Ordinal);

        foreach (string name in inlineNamedValueNames)
        {
            string displayName = ToSafeDisplayName(name);

            if (displayName.Length == 0 || !seenDisplayNames.Add(displayName))
                continue;

            actions.Add(
                $"Rotate issuer credentials for API Management named value '{displayName}' and migrate binding to a Key Vault reference.");
        }

        return actions;
    }

    /// <summary>
    /// Named-value identifiers are names only (never secret values), but still may carry control characters.
    /// Reuse <see cref="LogSanitizer"/> then cap length for operator-visible recommended actions.
    /// </summary>
    internal static string ToSafeDisplayName(string? name)
    {
        string sanitized = LogSanitizer.Sanitize(name?.Trim());

        if (sanitized.Length == 0)
            return string.Empty;

        if (sanitized.Length <= MaxDisplayNameLength)
            return sanitized;

        return sanitized[..MaxDisplayNameLength];
    }
}