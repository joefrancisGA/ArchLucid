namespace ArchLucid.ArtifactSynthesis.Validation;

/// <summary>
///     Ensures top-level architecture markdown uses the mandated <c>##</c> section headers from
///     <c>architecture-outputs.mdc</c> (second-level headings only; ignores deeper headings).
/// </summary>
public static class ArchitectureMarkdownSectionValidator
{
    /// <summary>
    ///     Ordered mandated section titles (display order matches product conventions).
    /// </summary>
    public static readonly string[] RequiredSectionTitles =
    [
        "Objective",
        "Assumptions",
        "Constraints",
        "Architecture Overview",
        "Component Breakdown",
        "Data Flow",
        "Security Model",
        "Operational Considerations",
    ];

    /// <summary>
    ///     Returns section titles that do not appear as an atx <c>##</c> heading line in <paramref name="markdown" />.
    /// </summary>
    public static IReadOnlyList<string> GetMissingSectionHeaders(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return [.. RequiredSectionTitles];

        bool[] found = new bool[RequiredSectionTitles.Length];
        int fenceLength = 0;
        char fenceMarker = default;

        foreach (string rawLine in markdown.Split(['\r', '\n'], StringSplitOptions.None))
        {
            ReadOnlySpan<char> line = rawLine.AsSpan().TrimStart(' ');

            if (rawLine.Length - line.Length > 3 || line.IsEmpty || line[0] == '\t')
                continue;

            if (TryReadFence(line, out char marker, out int markerLength))
            {
                ReadOnlySpan<char> remainder = line[markerLength..];

                if (fenceLength == 0 && (marker != '`' || !remainder.Contains('`')))
                {
                    fenceMarker = marker;
                    fenceLength = markerLength;
                    continue;
                }

                if (fenceLength > 0 && marker == fenceMarker && markerLength >= fenceLength
                    && remainder.Trim().IsEmpty)
                {
                    fenceLength = 0;
                    continue;
                }
            }

            if (fenceLength > 0 || line.Length < 3 || !line.StartsWith("##", StringComparison.Ordinal)
                || line[2] is not (' ' or '\t'))
                continue;

            ReadOnlySpan<char> headingText = line[3..].Trim();
            ReadOnlySpan<char> beforeClosingHashes = headingText.TrimEnd('#');
            if (beforeClosingHashes.Length < headingText.Length && !beforeClosingHashes.IsEmpty
                && beforeClosingHashes[^1] is ' ' or '\t')
            {
                headingText = beforeClosingHashes.TrimEnd();
            }

            for (int i = 0; i < RequiredSectionTitles.Length; i++)
            {
                if (headingText.Equals(RequiredSectionTitles[i], StringComparison.OrdinalIgnoreCase))
                    found[i] = true;
            }
        }

        List<string> missing = [];

        for (int i = 0; i < RequiredSectionTitles.Length; i++)
        {
            if (!found[i])
                missing.Add(RequiredSectionTitles[i]);
        }

        return missing;
    }

    private static bool TryReadFence(ReadOnlySpan<char> line, out char marker, out int length)
    {
        marker = line[0];
        length = 0;

        if (marker is not ('`' or '~'))
            return false;

        while (length < line.Length && line[length] == marker)
            length++;

        return length >= 3;
    }
}
