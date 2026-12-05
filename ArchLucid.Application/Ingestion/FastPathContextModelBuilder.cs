using System.Globalization;
using System.Text.RegularExpressions;

using ArchLucid.Contracts.Ingestion;

namespace ArchLucid.Application.Ingestion;

/// <summary>
///     Builds a minimal C4-shaped preview from a repository URL without cloning or LLM work (time-to-value helper).
/// </summary>
public static partial class FastPathContextModelBuilder
{
    /// <summary>Throws <see cref = "ArgumentException"/> when <paramref name = "rawUrl"/> is not an absolute http(s) URI.</summary>
    public static FastPathContextPreviewResponse Build(string? rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
            throw new ArgumentException("Repository URL is required.", nameof(rawUrl));
        string trimmed = rawUrl.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException("Repository URL must be an absolute http(s) URI.", nameof(rawUrl));
        }

        // Decode display text without turning escaped path delimiters or controls into literal characters.
        string displayPath = uri.GetComponents(UriComponents.Path, UriFormat.SafeUnescaped);
        string systemTitle = SlugToTitle(ExtractRepositorySlug(displayPath, uri.Host));
        List<FastPathContextElementDto> elements =
        [
            new()
            {
                ElementId = "fast-system-1",
                Name = systemTitle,
                Kind = "SoftwareSystem",
                ReasoningTrace = "Heuristic placeholder from repository URL only; repository contents were not read."
            },
            new()
            {
                ElementId = "fast-container-app",
                Name = $"{systemTitle} workload",
                Kind = "Container",
                ReasoningTrace = "Heuristic placeholder for compute / application tier. Repository contents were not read."
            },
            new()
            {
                ElementId = "fast-container-data",
                Name = $"{systemTitle} data",
                Kind = "Container",
                ReasoningTrace = "Heuristic placeholder for persistence. Repository contents were not read."
            }
        ];
        string[] tokens = RepositoryTokenSeparators().Split($"{uri.IdnHost}/{displayPath}");
        if (tokens.Contains("api", StringComparer.OrdinalIgnoreCase))
        {
            elements.Add(new FastPathContextElementDto
            {
                ElementId = "fast-container-api",
                Name = "Public HTTP API",
                Kind = "Container",
                ReasoningTrace = "Heuristic: 'api' token detected in URL or slug — likely HTTP boundary."
            });
        }

        if (tokens.Any(IsWebToken))
        {
            elements.Add(new FastPathContextElementDto
            {
                ElementId = "fast-container-web",
                Name = "Web client",
                Kind = "Container",
                ReasoningTrace = "Heuristic: UI/web/front token detected in URL or slug — likely browser or SPA surface."
            });
        }

        return new FastPathContextPreviewResponse
        {
            SourceUrl = trimmed,
            Elements = elements,
            Mode = "heuristic-v1-not-from-repository",
        };
    }

    private static bool IsWebToken(string token) =>
        token.ToUpperInvariant() is "UI" or "WEB" or "FRONT" or "FRONTEND" or "WEBAPP" or "WEBCLIENT";

    [GeneratedRegex(@"[^\p{L}\p{Nd}]+", RegexOptions.CultureInvariant)]
    private static partial Regex RepositoryTokenSeparators();

    private static string ExtractRepositorySlug(string path, string host)
    {
        ReadOnlySpan<char> span = path.AsSpan().Trim('/');
        if (span.IsEmpty)
            return host;
        int slash = span.LastIndexOf('/');
        ReadOnlySpan<char> last = slash >= 0 ? span[(slash + 1)..] : span;
        if (last.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            last = last[..^4];
        string name = last.ToString();
        return name.Length > 0 ? name : host;
    }

    private static string SlugToTitle(string slug)
    {
        const string fallbackTitle = "Target system";
        if (string.IsNullOrWhiteSpace(slug))
            return fallbackTitle;

        string[] parts = slug.Split(['-', '_'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return fallbackTitle;

        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            int initialLength = StringInfo.GetNextTextElementLength(p.AsSpan());
            parts[i] = p[..initialLength].ToUpperInvariant() + p[initialLength..].ToLowerInvariant();
        }

        return string.Join(' ', parts);
    }
}
