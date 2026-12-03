using System.Globalization;

namespace ArchLucid.Retrieval.Chunking;

/// <summary>Finds text-element boundaries while keeping a hard UTF-16 window budget.</summary>
internal sealed class TextWindowBoundaries
{
    private readonly string _text;
    private readonly int[]? _textElements;

    internal TextWindowBoundaries(string text)
    {
        _text = text;
        // The common ASCII path does not need a per-character index. Line endings are trimmed by the caller.
        foreach (char value in text)
        {
            if (char.IsAscii(value))
                continue;

            _textElements = StringInfo.ParseCombiningCharacters(text);
            break;
        }
    }

    internal int AtOrBefore(int index)
    {
        if (_textElements is null || index == _text.Length)
            return index;

        int result = Array.BinarySearch(_textElements, index);
        return result >= 0 ? index : _textElements[~result - 1];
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
