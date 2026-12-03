using System.Globalization;

namespace ArchLucid.Retrieval.Chunking;

/// <summary>Finds text-element boundaries while keeping a hard UTF-16 window budget.</summary>
internal sealed class TextWindowBoundaries
{
    private readonly string _text;

    // Lazily initialized, because building the full text-element index can be expensive for long strings.
    private int[]? _textElements;
    private readonly bool _mayNeedTextElements;

    internal TextWindowBoundaries(string text)
    {
        _text = text;

        // The common ASCII (and "simple BMP") path does not need a per-character index.
        // Only build the text-element index if the string contains code units that can affect
        // text-element (grapheme cluster) boundaries beyond scalar boundaries.
        foreach (char value in text)
        {
            if (char.IsAscii(value))
                continue;

            if (MayNeedTextElementIndex(value))
            {
                _mayNeedTextElements = true;
                break;
            }
        }
    }

    internal int AtOrBefore(int index)
    {
        if (index == _text.Length)
            return index;

        if (_mayNeedTextElements && _textElements is null)
            _textElements = StringInfo.ParseCombiningCharacters(_text);

        if (_textElements is null)
            return index;

        int result = Array.BinarySearch(_textElements, index);
        return result >= 0 ? index : _textElements[~result - 1];
    }

    private static bool MayNeedTextElementIndex(char value)
    {
        // Surrogates imply supplementary scalars and potential grapheme clusters.
        if (char.IsSurrogate(value))
            return true;

        // Combining marks can form multi-code-point text elements.
        UnicodeCategory category = char.GetUnicodeCategory(value);
        if (category is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark)
        {
            return true;
        }

        // Joiners / variation selectors can affect grapheme cluster boundaries.
        // ZWJ (U+200D), ZWNJ (U+200C), Variation Selectors (U+FE00..U+FE0F).
        if (value is '\u200C' or '\u200D')
            return true;

        if (value >= '\uFE00' && value <= '\uFE0F')
            return true;

        return false;
    }

    internal int WindowEnd(int start, int maxChars)
    {
        int limit = start + Math.Min(maxChars, _text.Length - start);
        int end = AtOrBefore(limit);
        if (end > start)
            return end;

        // An individual text element may exceed a caller's budget. Split it only between scalars.
        end = limit < _text.Length && char.IsSurrogatePair(_text, limit - 1) ? limit - 1 : limit;
        if (end == start)
            throw new ArgumentOutOfRangeException(nameof(maxChars), "The window cannot hold a complete Unicode scalar.");

        return end;
    }

    internal int NextStart(int start, int end, int requestedStart)
    {
        int next = AtOrBefore(Math.Min(end, requestedStart));

        // Drop overlap if rounding back would stall. The preceding window already covered through end.
        return next > start ? next : end;
    }
}
