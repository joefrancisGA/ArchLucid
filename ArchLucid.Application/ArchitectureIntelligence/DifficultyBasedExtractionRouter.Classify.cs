using System.Text.RegularExpressions;
using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Application.ArchitectureIntelligence;

public sealed partial class DifficultyBasedExtractionRouter
{
    private static readonly string[] HumanReviewRegulatoryMarkers =
    [
        "regulation",
        "compliance",
        "pii",
        "personal data",
        "phi",
        "gdpr",
        "hipaa",
        "hipaa-security-rule",
        "ccpa",
        "soc 2",
        "soc-2",
        "pci",
        "pci-dss",
        "pci-dss-4.0",
        "iso 27001",
        "iso-27001",
        "fedramp",
        "fedramp-moderate",
        "nist-800-171",
        "cmmc-level-2",
        "nist",
        "sox",
        "glba",
        "lgpd",
        "data protection",
    ];

    public ExtractionDifficulty Classify(string sourceText)
    {
        if (string.IsNullOrWhiteSpace(sourceText))
        {
            return ExtractionDifficulty.ClearExtraction;
        }

        // Ambiguity / human-review signals must outrank superficial "structured" markers (tables, YAML
        // front matter, JSON braces). Otherwise contradictory content is stamped DirectlyEstablished.

        if (RequiresHumanReview(sourceText))
        {
            return ExtractionDifficulty.HumanReviewRequired;
        }

        if (LooksAmbiguous(sourceText))
        {
            return ExtractionDifficulty.AmbiguousExtraction;
        }

        if (LooksStructured(sourceText))
        {
            return ExtractionDifficulty.StructuredParse;
        }

        return ExtractionDifficulty.ClearExtraction;
    }

    private static bool LooksStructured(string sourceText)
    {
        string trimmed = sourceText.TrimStart();

        if (trimmed.StartsWith("{", StringComparison.Ordinal)
            || trimmed.StartsWith("[", StringComparison.Ordinal)
            || trimmed.StartsWith("---", StringComparison.Ordinal))
        {
            return true;
        }

        string[] lines = sourceText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (lines.Length < 2)
        {
            return false;
        }

        int pipeLines = lines.Count(line => line.Contains('|', StringComparison.Ordinal));

        return pipeLines >= 2;
    }

    private static bool RequiresHumanReview(string sourceText)
    {
        if (ContainsAny(sourceText, HumanReviewRegulatoryMarkers))
        {
            return true;
        }

        if (!sourceText.Contains('|', StringComparison.Ordinal))
        {
            return false;
        }

        return ContainsAny(FlattenPipeTableRowsForRegulatoryScan(sourceText), HumanReviewRegulatoryMarkers);
    }

    /// <summary>
    ///     Joins pipe-table cell text with spaces so regulatory phrases split across columns still match markers (e.g. SOC | 2).
    /// </summary>
    private static string FlattenPipeTableRowsForRegulatoryScan(string sourceText)
    {
        string[] lines = sourceText.Split('\n');
        System.Text.StringBuilder builder = new();

        foreach (string line in lines)
        {
            if (!line.Contains('|', StringComparison.Ordinal))
            {
                continue;
            }

            foreach (string segment in line.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (builder.Length > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(segment);
            }

            builder.Append(' ');
        }

        return builder.Length == 0 ? sourceText : builder.ToString();
    }

    private static bool LooksAmbiguous(string sourceText)
    {
        if (sourceText.Length > AmbiguousLengthThreshold)
        {
            return true;
        }

        return ContainsPhraseMarker(sourceText, "target state")
            || ContainsPhraseMarker(sourceText, "current state")
            || ContainsPhraseMarker(sourceText, "future state")
            || ContainsPhraseMarker(sourceText, "present state")
            || ContainsTokenMarker(sourceText, "to-be")
            || ContainsPhraseMarker(sourceText, "to be")
            || ContainsTokenMarker(sourceText, "as-is")
            || ContainsPhraseMarker(sourceText, "as is")
            || ContainsPhraseMarker(sourceText, "trust boundary")
            || ContainsContradictMarker(sourceText);
    }

    private static bool ContainsContradictMarker(string sourceText) =>
        ContradictWordPattern().IsMatch(sourceText);

    private static bool ContainsPhraseMarker(string sourceText, string marker) =>
        FindBoundedMarkerIndex(sourceText, marker, 0) >= 0;

    private static bool ContainsTokenMarker(string sourceText, string marker) =>
        ContainsPhraseMarker(sourceText, marker);

    private static int FindTokenMarkerIndex(string sourceText, string marker, int startIndex) =>
        FindBoundedMarkerIndex(sourceText, marker, startIndex);

    private static int FindBoundedMarkerIndex(string sourceText, string marker, int startIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marker);

        ReadOnlySpan<char> text = sourceText.AsSpan();
        ReadOnlySpan<char> needle = marker.AsSpan();

        if (startIndex < 0 || startIndex > text.Length)
        {
            return -1;
        }

        for (int index = startIndex; index < text.Length; index++)
        {
            if (!TryMatchBoundedMarker(text, index, needle, out int matchLength))
            {
                continue;
            }

            bool startOk = index == 0 || IsValidMarkerStartBoundary(text[index - 1]);
            int end = index + matchLength;
            bool endOk = end >= text.Length || IsValidMarkerEndBoundary(text[end]);

            if (startOk && endOk)
            {
                return index;
            }
        }

        return -1;
    }

    private static bool TryMatchBoundedMarker(
        ReadOnlySpan<char> text,
        int startIndex,
        ReadOnlySpan<char> needle,
        out int matchLength)
    {
        matchLength = 0;
        int position = startIndex;

        for (int needleIndex = 0; needleIndex < needle.Length; needleIndex++)
        {
            if (needle[needleIndex] == ' ')
            {
                if (position >= text.Length || !char.IsWhiteSpace(text[position]))
                {
                    return false;
                }

                while (position < text.Length && char.IsWhiteSpace(text[position]))
                {
                    position++;
                }

                continue;
            }

            if (needle[needleIndex] == '-')
            {
                if (position >= text.Length || !MatchesAsciiHyphenNeedle(text[position]))
                {
                    return false;
                }

                position++;
                continue;
            }

            if (position >= text.Length
                || char.ToUpperInvariant(text[position]) != char.ToUpperInvariant(needle[needleIndex]))
            {
                return false;
            }

            position++;
        }

        matchLength = position - startIndex;
        return true;
    }

    private static bool MatchesAsciiHyphenNeedle(char c) =>
        c == '-' || c is '\u2011' or '\u2012' or '\u2013' or '\u2015' or '\u2212' or '\u00AD' or '\u30FB';

    private static bool ContainsAny(string sourceText, params string[] needles)
    {
        return needles.Any(needle => ContainsHumanReviewMarker(sourceText, needle));
    }

    private static bool ContainsHumanReviewMarker(string sourceText, string marker)
    {
        if (FindBoundedMarkerIndex(sourceText, marker, 0) >= 0)
        {
            return true;
        }

        if (!marker.Contains(' ')
            && !marker.Contains('-')
            && !marker.EndsWith("s", StringComparison.OrdinalIgnoreCase)
            && FindBoundedMarkerIndex(sourceText, marker + "s", 0) >= 0)
        {
            return true;
        }

        return false;
    }

    [GeneratedRegex(@"\bcontradict(?:s|ed|ing|ion)?\b", RegexOptions.IgnoreCase)]
    private static partial Regex ContradictWordPattern();
}
