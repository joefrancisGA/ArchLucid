namespace ArchLucid.Application.Architecture;

internal static class SecondOrderRiskRecommendedOptionBinding
{
    internal static string? TryExtractCandidateId(string recommendedOptionId)
    {
        if (string.IsNullOrWhiteSpace(recommendedOptionId))
        {
            return null;
        }

        string trimmed = recommendedOptionId.Trim();
        const string sharedPrefix = "shared-module:";
        const string resourcePrefix = "resource:";
        const string guardrailPrefix = "guardrail:";

        if (trimmed.StartsWith(sharedPrefix, StringComparison.Ordinal))
        {
            return trimmed[sharedPrefix.Length..].Trim();
        }

        if (trimmed.StartsWith(resourcePrefix, StringComparison.Ordinal))
        {
            return ExtractCandidateBeforeSuffix(trimmed[resourcePrefix.Length..]);
        }

        if (trimmed.StartsWith(guardrailPrefix, StringComparison.Ordinal))
        {
            return ExtractCandidateBeforeSuffix(trimmed[guardrailPrefix.Length..]);
        }

        return null;
    }

    private static string? ExtractCandidateBeforeSuffix(string remainder)
    {
        int delimiter = remainder.IndexOf(':', StringComparison.Ordinal);

        if (delimiter <= 0)
        {
            return remainder.Trim().Length == 0 ? null : remainder.Trim();
        }

        return remainder[..delimiter].Trim();
    }
}