namespace ArchLucid.Retrieval.Chunking;

/// <summary>
///     Splits policy-pack rule text into semantic chunks (header line + sentence windows for long descriptions).
/// </summary>
public sealed class PolicyPackChunker : ITextChunker
{
    private const int DefaultMaxChars = 900;
    private const int DefaultOverlap = 120;

    private readonly SimpleTextChunker _fallback = new();

    /// <inheritdoc />
    public IReadOnlyList<string> Chunk(string text, int maxChars = DefaultMaxChars, int overlap = DefaultOverlap)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxChars);

        string trimmed = text.Trim();

        if (trimmed.Length <= maxChars)
            return [trimmed];

        int headerEnd = trimmed.IndexOf("): ", StringComparison.Ordinal);

        if (headerEnd >= 0)
            headerEnd += 1;
        else
            headerEnd = trimmed.IndexOf(':');

        if (headerEnd < 0 || headerEnd >= trimmed.Length - 1)
            return _fallback.Chunk(trimmed, maxChars, overlap);

        string header = trimmed[..(headerEnd + 1)].Trim();
        string body = trimmed[(headerEnd + 1)..].Trim();

        int bodyBudget = maxChars - header.Length - 1;
        if (bodyBudget <= 0 || string.IsNullOrWhiteSpace(body))
            return _fallback.Chunk(trimmed, maxChars, overlap);

        List<string> bodyChunks = SplitSentences(body, bodyBudget, overlap);
        List<string> chunks = [];

        foreach (string bodyChunk in bodyChunks)
        {
            string combined = $"{header} {bodyChunk}".Trim();

            if (!string.IsNullOrWhiteSpace(combined))
                chunks.Add(combined);
        }

        return chunks.Count > 0 ? chunks : _fallback.Chunk(trimmed, maxChars, overlap);
    }

    private static List<string> SplitSentences(string body, int maxChars, int overlap)
    {
        if (body.Length <= maxChars)
            return [body];

        List<string> sentences = [];
        int retained = Math.Clamp(overlap, 0, maxChars - 1);
        int start = 0;

        while (start < body.Length)
        {
            int length = Math.Min(maxChars, body.Length - start);
            int end = start + length;
            if (end < body.Length)
            {
                int boundary = body.AsSpan(start, length).LastIndexOfAny('.', '!', '?') + 1;
                // A boundary inside the retained overlap would barely advance the next chunk.
                if (boundary > retained)
                    end = start + boundary;
            }

            string slice = body[start..end].Trim();
            if (slice.Length > 0)
                sentences.Add(slice);

            if (end == body.Length)
                break;

            start = end - retained;
        }

        return sentences;
    }
}
