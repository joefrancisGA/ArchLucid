namespace ArchLucid.Retrieval.Chunking;

/// <summary>
///     Character-window chunker with overlap and Unicode-safe boundaries; no sentence awareness.
/// </summary>
public sealed class SimpleTextChunker : ITextChunker
{
    /// <inheritdoc />
    public IReadOnlyList<string> Chunk(string text, int maxChars = 1200, int overlap = 150)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxChars);

        TextWindowBoundaries boundaries = new(text);
        int stride = maxChars - Math.Clamp(overlap, 0, maxChars - 1);
        List<string> chunks = [];
        int index = 0;

        while (index < text.Length)
        {
            int end = boundaries.WindowEnd(index, maxChars);
            string chunk = text[index..end].Trim();

            if (!string.IsNullOrWhiteSpace(chunk))
                chunks.Add(chunk);

            if (end == text.Length)
                break;

            index = boundaries.NextStart(index, end, index + Math.Min(stride, end - index));
        }

        return chunks;
    }
}
