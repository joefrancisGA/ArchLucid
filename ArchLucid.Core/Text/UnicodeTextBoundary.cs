using System.Globalization;
using System.Text;

namespace ArchLucid.Core.Text;

/// <summary>Clips well-formed input to an existing UTF-16 code-unit budget without splitting text.</summary>
public static class UnicodeTextBoundary
{
    /// <summary>Returns a prefix for storage, wire contracts, and other scalar-oriented consumers.</summary>
    public static string ScalarPrefix(string text, int maxUnits)
    {
        int end = Math.Clamp(maxUnits, 0, text.Length);
        if (end > 0 && end < text.Length && char.IsSurrogatePair(text, end - 1))
            end--;

        return text[..end];
    }

    /// <summary>Returns a display prefix ending between full text elements within the same budget.</summary>
    public static string DisplayPrefix(string text, int maxUnits) =>
        text[..DisplayPrefixLength(text.AsSpan(), maxUnits)];

    /// <summary>Returns the UTF-16 length of a text-element-aligned prefix for display.</summary>
    public static int DisplayPrefixLength(ReadOnlySpan<char> text, int maxUnits)
    {
        int limit = Math.Clamp(maxUnits, 0, text.Length);
        if (limit == 0 || limit == text.Length)
            return limit;

        if (Ascii.IsValid(text[..(limit + 1)]))
            return text[limit - 1] == '\r' && text[limit] == '\n' ? limit - 1 : limit;

        int end = 0;
        while (end < limit)
        {
            int length = StringInfo.GetNextTextElementLength(text[end..]);
            if (length > limit - end)
                break;

            end += length;
        }

        return end;
    }

    /// <summary>Returns the first display boundary at or after the requested offset.</summary>
    public static int DisplayStartAtOrAfter(string text, int minUnits)
    {
        int limit = Math.Clamp(minUnits, 0, text.Length);
        int start = 0;
        while (start < limit)
            start += StringInfo.GetNextTextElementLength(text.AsSpan(start));

        return start;
    }
}
