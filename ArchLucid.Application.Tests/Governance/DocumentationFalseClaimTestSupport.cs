using System.Text.RegularExpressions;

namespace ArchLucid.Application.Tests.Governance;

/// <summary>
///     Negation-aware false-claim scanning for documentation and rank-prose honesty tests (mirrors scripts/ci/tests/ci_test_helpers.py).
/// </summary>
internal static class DocumentationFalseClaimTestSupport
{
    internal const int HonestyFalseClaimLookbackChars = 160;

    private const int HonestyNegationMaxInterveningWords = 12;

    private static readonly Regex NegatedFalseClaimPrefixRe = new(
        $@"(?:"
        + @"\bnot(?:\s+(?:a|an|any|the))?\s*"
        + $@"|(?:\bdo\s+not|\bdon['\u2019]t)(?:\s+(?:claim|imply|assert|say))?"
        + $@"(?:\s+[\w'-]+|[:;,.]|[\u2010-\u2015\u2212-]){{0,{HonestyNegationMaxInterveningWords}}}\s*"
        + @"|(?:\bdoes\s+not\b(?:\s+[\w'-]+){0,6}\s*|\bno\b\s*|\bunmapped\b\s*)"
        + @")$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static readonly Regex FalseMitreAttackCoverageRe = new(
        @"\b(?:MITRE[\s-]+ATT&CK|ATT&CK)[\s\u00A0\u2010-\u2015\u2212-]+(?:coverage|detects|detection)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static readonly Regex FalseMappedToAttackRe = new(
        @"\b(?:mapped|maps)\s+to\s+(?:MITRE|ATT&CK)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static Match? FirstNonNegatedPatternMatch(string text, Regex pattern)
    {
        if (text is null)
            throw new ArgumentNullException(nameof(text));

        if (pattern is null)
            throw new ArgumentNullException(nameof(pattern));

        foreach (Match match in pattern.Matches(text))
        {
            if (IsNegatedFalseClaimBeforeMatch(text, match.Index))
                continue;

            return match;
        }

        return null;
    }

    internal static bool IsNegatedFalseClaimBeforeMatch(string text, int matchStart)
    {
        int prefixStart = Math.Max(0, matchStart - HonestyFalseClaimLookbackChars);
        string prefix = text[prefixStart..matchStart].TrimEnd();

        if (prefix.Length == 0)
            return false;

        string normalizedPrefix = NormalizeHonestyNegationPrefix(prefix);

        return NegatedFalseClaimPrefixRe.IsMatch(normalizedPrefix);
    }

    private static string NormalizeHonestyNegationPrefix(string prefix)
    {
        string normalized = prefix.Replace("*", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("`", string.Empty, StringComparison.Ordinal)
            .Replace(">", " ", StringComparison.Ordinal);

        normalized = Regex.Replace(normalized, @"[,;]", " ");
        normalized = Regex.Replace(normalized, @"[:]", " ");
        normalized = Regex.Replace(normalized, @"[\u2010-\u2015\u2212—–-]", " ");
        normalized = Regex.Replace(normalized, @"\s+", " ").TrimEnd();

        return normalized;
    }
}