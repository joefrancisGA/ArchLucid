using Microsoft.Net.Http.Headers;

namespace ArchLucid.Api.Http;

/// <summary>Resolves pilot value report response format from the Accept header.</summary>
public static class PilotValueReportAcceptFormat
{
    public static bool PrefersMarkdown(string? acceptHeader)
    {
        if (string.IsNullOrWhiteSpace(acceptHeader))
            return false;

        IList<MediaTypeHeaderValue> mediaTypes = ParseAcceptHeader(acceptHeader);

        if (mediaTypes.Count == 0)
            return acceptHeader.Contains("text/markdown", StringComparison.OrdinalIgnoreCase);

        // The most specific applicable range controls quality, even when it excludes the type.
        FormatMatch markdown = GetEffectiveMatch(mediaTypes, "text/markdown");
        FormatMatch json = GetEffectiveMatch(mediaTypes, "application/json");

        if (markdown.Quality <= 0)
            return false;

        if (markdown.Quality != json.Quality)
            return markdown.Quality > json.Quality;

        // Preserve the report's Markdown default when JSON is only matched by a wildcard.
        // Otherwise only the winning concrete ranges participate in the header-order tie.
        return json.Specificity < 2 || (markdown.Specificity == 2 && markdown.Index < json.Index);
    }

    private static List<MediaTypeHeaderValue> ParseAcceptHeader(string acceptHeader)
    {
        List<MediaTypeHeaderValue> mediaTypes = [];
        string[] parts = acceptHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (string part in parts)
        {
            if (MediaTypeHeaderValue.TryParse(part, out MediaTypeHeaderValue? parsed))
                mediaTypes.Add(parsed);
        }

        return mediaTypes;
    }

    private static FormatMatch GetEffectiveMatch(IList<MediaTypeHeaderValue> mediaTypes, string requestedMediaType)
    {
        FormatMatch best = new(Quality: 0, Specificity: -1, Index: -1);

        for (int index = 0; index < mediaTypes.Count; index++)
        {
            MediaTypeHeaderValue candidate = mediaTypes[index];
            if (!candidate.MatchesMediaType(requestedMediaType))
                continue;

            int specificity = string.Equals(candidate.MediaType.Value, requestedMediaType, StringComparison.OrdinalIgnoreCase)
                ? 2
                : string.Equals(candidate.MediaType.Value, "*/*", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
            double quality = candidate.Quality ?? 1.0;

            if (specificity > best.Specificity || (specificity == best.Specificity && quality > best.Quality))
                best = new FormatMatch(quality, specificity, index);
        }

        return best;
    }

    private readonly record struct FormatMatch(double Quality, int Specificity, int Index);
}
