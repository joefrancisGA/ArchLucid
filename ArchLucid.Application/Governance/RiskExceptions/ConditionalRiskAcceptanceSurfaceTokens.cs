namespace ArchLucid.Application.Governance;

/// <summary>Parses pinned exposure surface tokens from stored approval facts.</summary>
internal static class ConditionalRiskAcceptanceSurfaceTokens
{
    private static readonly char[] Delimiters = [',', ';', '|', '\n', '\r', '\t', ' '];

    internal static IReadOnlyList<string> FromOriginalExposure(string? originalExposure)
    {
        if (string.IsNullOrWhiteSpace(originalExposure))
            return [];

        string[] parts = originalExposure.Split(Delimiters, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        HashSet<string> tokens = new(StringComparer.Ordinal);

        foreach (string part in parts)
        {
            if (part.Length is 0 or > 256)
                continue;

            if (part.Any(char.IsControl))
                continue;

            tokens.Add(part);
        }

        return tokens.OrderBy(static token => token, StringComparer.Ordinal).ToArray();
    }
}