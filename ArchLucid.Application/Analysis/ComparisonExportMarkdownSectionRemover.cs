using System.Globalization;
using System.Text;
using ArchLucid.Contracts.Text;

namespace ArchLucid.Application.Analysis;

/// <summary>
///     Strips a level-2 markdown section from comparison export summary text before HTML/PDF/DOCX re-append.
/// </summary>
internal static class ComparisonExportMarkdownSectionRemover
{
    internal static string RemoveSection(string markdown, string heading)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentException.ThrowIfNullOrWhiteSpace(heading);

        int start = IndexOfHeadingLine(markdown, heading);

        if (start < 0)
            return markdown;

        int headingLineEnd = FindLineEnd(markdown, start);
        int searchFrom = AdvancePastLineBreak(markdown, headingLineEnd);
        int nextSection = IndexOfNextSectionBoundaryHeadingLine(markdown, searchFrom, heading);

        if (nextSection < 0)
            return markdown[..start].TrimEnd();

        return (markdown[..start] + markdown[nextSection..]).Trim();
    }

    private static int IndexOfHeadingLine(string markdown, string heading) =>
        IndexOfHeadingOutsideFences(markdown, 0, heading, findBoundary: false);

    private static int IndexOfNextSectionBoundaryHeadingLine(string markdown, int searchFrom, string removedHeading) =>
        IndexOfHeadingOutsideFences(markdown, searchFrom, removedHeading, findBoundary: true);

    private static int IndexOfHeadingOutsideFences(string markdown, int lineStart, string heading, bool findBoundary)
    {
        MarkdownFence fence = default;
        MarkdownList list = default;

        while (lineStart < markdown.Length)
        {
            int lineEnd = FindLineEnd(markdown, lineStart);
            ReadOnlySpan<char> line = markdown.AsSpan(lineStart, lineEnd - lineStart);

            // Sections belong to the report, not to examples or headings inside list items.
            // A fence already in progress owns the line, including list-looking code.
            bool nestedInList = !fence.IsOpen && list.Consumes(line);
            if (!nestedInList && !fence.Consumes(line))
            {
                ReadOnlySpan<char> trimmed = TrimHeadingLine(line);
                if (findBoundary
                    ? IsSectionBoundaryHeadingLine(trimmed) && !LineMatchesHeading(trimmed, heading)
                    : LineMatchesHeading(trimmed, heading))
                    return lineStart;
            }

            lineStart = AdvancePastLineBreak(markdown, lineEnd);
        }

        return -1;
    }

    private struct MarkdownList
    {
        private int _contentIndent;

        public bool Consumes(ReadOnlySpan<char> line)
        {
            int start = 0;
            int indent = AdvanceWhitespace(line, ref start, 0);

            // Blank lines between a list paragraph and its next block do not end the item.
            if (start == line.Length || (_contentIndent != 0 && indent >= _contentIndent))
                return _contentIndent != 0;

            _contentIndent = 0;
            if (indent > 3)
                return false;

            int end = start;
            char marker = line[end];
            if (marker is '-' or '+' or '*')
            {
                if ((marker is '-' or '*') && IsThematicBreak(line[start..], marker))
                    return false;

                end++;
            }
            else
            {
                while (end < line.Length && char.IsAsciiDigit(line[end]))
                    end++;

                if (end - start is < 1 or > 9 || end == line.Length || line[end] is not ('.' or ')'))
                    return false;

                end++;
            }

            int markerEndColumn = indent + end - start;
            int contentColumn = AdvanceWhitespace(line, ref end, markerEndColumn);
            int padding = contentColumn - markerEndColumn;
            if (padding == 0 && end < line.Length)
                return false;

            _contentIndent = markerEndColumn + (padding is >= 1 and <= 4 && end < line.Length ? padding : 1);
            return true;
        }

        private static int AdvanceWhitespace(ReadOnlySpan<char> line, ref int index, int column)
        {
            while (index < line.Length && line[index] is ' ' or '\t')
            {
                column += line[index] == '\t' ? 4 - column % 4 : 1;
                index++;
            }

            return column;
        }

        private static bool IsThematicBreak(ReadOnlySpan<char> line, char marker)
        {
            int count = 0;
            foreach (char c in line)
            {
                if (c == marker)
                    count++;
                else if (c is not (' ' or '\t'))
                    return false;
            }

            return count >= 3;
        }
    }

    private struct MarkdownFence
    {
        private char _marker;
        private int _width;

        public readonly bool IsOpen => _width > 0;

        public bool Consumes(ReadOnlySpan<char> line)
        {
            int indent = 0;
            while (indent < line.Length && line[indent] == ' ')
                indent++;

            if (indent > 3 || indent == line.Length || line[indent] is not ('`' or '~'))
                return _width > 0;

            char marker = line[indent];
            int end = indent;
            while (end < line.Length && line[end] == marker)
                end++;

            int width = end - indent;
            ReadOnlySpan<char> rest = line[end..];

            if (_width > 0)
            {
                if (marker == _marker && width >= _width && rest.Trim().IsEmpty)
                    _width = 0;

                return true;
            }

            if (width < 3 || (marker == '`' && rest.Contains('`')))
                return false;

            _marker = marker;
            _width = width;
            return true;
        }
    }

    private static bool IsSectionBoundaryHeadingLine(ReadOnlySpan<char> trimmedLine) =>
        IsLevel2MarkdownHeadingLine(trimmedLine) || IsLevel1MarkdownHeadingLine(trimmedLine);

    private static bool IsLevel1MarkdownHeadingLine(ReadOnlySpan<char> trimmedLine)
    {
        if (trimmedLine.Length < 2 || trimmedLine[0] != '#')
            return false;

        if (trimmedLine.Length >= 2 && trimmedLine[1] == '#')
            return false;

        return trimmedLine[1] == ' ';
    }

    private static bool IsLevel2MarkdownHeadingLine(ReadOnlySpan<char> trimmedLine)
    {
        if (trimmedLine.Length < 3 || trimmedLine[0] != '#' || trimmedLine[1] != '#')
            return false;

        if (trimmedLine.Length >= 3 && trimmedLine[2] == '#')
            return false;

        return trimmedLine.Length == 2 || trimmedLine[2] == ' ';
    }

    private static int FindLineEnd(string markdown, int lineStart)
    {
        for (int i = lineStart; i < markdown.Length; i++)
        {
            if (markdown[i] is '\n' or '\r')
                return i;
        }

        return markdown.Length;
    }

    private static int AdvancePastLineBreak(string markdown, int lineBreakIndex)
    {
        if (lineBreakIndex >= markdown.Length)
            return markdown.Length;

        if (markdown[lineBreakIndex] == '\r')
        {
            return lineBreakIndex + 1 < markdown.Length && markdown[lineBreakIndex + 1] == '\n'
                ? lineBreakIndex + 2
                : lineBreakIndex + 1;
        }

        return lineBreakIndex + 1;
    }

    private static bool LineMatchesHeading(ReadOnlySpan<char> trimmedLine, string heading)
    {
        if (trimmedLine.Equals(heading.AsSpan(), StringComparison.OrdinalIgnoreCase))
            return true;

        return string.Equals(
            NormalizeHeadingLine(trimmedLine.ToString()),
            heading,
            StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeHeadingLine(string line)
    {
        if (line.Length == 0)
            return line;

        char[] buffer = new char[line.Length];
        int writeIndex = 0;

        for (int i = 0; i < line.Length; i++)
        {
            char candidate = line[i];

            if (ShouldRemoveInvisibleFormatting(candidate))
                continue;

            buffer[writeIndex++] = MapHeadingCharacter(candidate);
        }

        string normalized = new string(buffer, 0, writeIndex).Trim();

        while (normalized.Contains("  ", StringComparison.Ordinal))
            normalized = normalized.Replace("  ", " ", StringComparison.Ordinal);

        return normalized.Normalize(NormalizationForm.FormC);
    }

    private static bool ShouldRemoveInvisibleFormatting(char candidate)
    {
        if (candidate == '\uFEFF')
            return true;

        if (candidate is >= '\uFE00' and <= '\uFE0F')
            return true;

        UnicodeCategory category = char.GetUnicodeCategory(candidate);

        return category is UnicodeCategory.Format or UnicodeCategory.NonSpacingMark;
    }

    private static char MapHeadingCharacter(char candidate)
    {
        if (ShouldSubstituteWithAsciiSpace(candidate))
            return ' ';

        if (candidate is >= '\uFF01' and <= '\uFF5E')
            candidate = (char)(candidate - 0xFEE0);

        return UnicodeLatinHomoglyphMapper.MapToLatinLookalike(candidate);
    }

    private static bool ShouldSubstituteWithAsciiSpace(char candidate)
    {
        if (candidate == ' ')
            return false;

        return char.IsWhiteSpace(candidate);
    }

    private static ReadOnlySpan<char> TrimHeadingLine(ReadOnlySpan<char> line)
    {
        line = line.Trim();

        if (line.Length > 0 && line[0] == '\uFEFF')
            line = line[1..].TrimStart();

        return line;
    }
}
