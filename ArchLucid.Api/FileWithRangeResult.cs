using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace ArchLucid.Api;

/// <summary>
///     Returns file content with support for HTTP Range requests (RFC 7233).
///     Sets Accept-Ranges: bytes and responds with 206 Partial Content when a valid Range header is present.
/// </summary>
public sealed class FileWithRangeResult(
    HttpRequest request,
    byte[] fileContents,
    string contentType,
    string fileDownloadName)
    : IActionResult
{
    public async Task ExecuteResultAsync(ActionContext context)
    {
        HttpResponse response = context.HttpContext.Response;
        response.Headers["Accept-Ranges"] = "bytes";
        response.Headers.ContentDisposition = BuildContentDisposition(fileDownloadName);

        long totalLength = fileContents.LongLength;
        if (totalLength == 0)
        {
            response.ContentLength = 0;
            response.StatusCode = StatusCodes.Status200OK;
            response.ContentType = contentType;
            return;
        }

        (long Start, long End)? range = ParseRange(request.Headers.Range, totalLength);
        if (range is { Start: var start, End: var end })
        {
            long length = end - start + 1;
            response.StatusCode = StatusCodes.Status206PartialContent;
            response.Headers["Content-Range"] = $"bytes {start}-{end}/{totalLength}";
            response.ContentLength = length;
            response.ContentType = contentType;

            await response.Body.WriteAsync(fileContents.AsMemory((int)start, (int)length),
                context.HttpContext.RequestAborted);
            return;
        }

        response.StatusCode = StatusCodes.Status200OK;
        response.ContentLength = totalLength;
        response.ContentType = contentType;
        await response.Body.WriteAsync(fileContents, context.HttpContext.RequestAborted);
    }

    private static string BuildContentDisposition(string fileName)
    {
        string sanitized = fileName
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal);

        if (sanitized.Any(static character => character > 0x7F))
        {
            // Send an ASCII fallback for legacy clients and the original UTF-8 name in filename*.
            ContentDispositionHeaderValue disposition = new("attachment");
            disposition.SetHttpFileName(sanitized);
            return disposition.ToString();
        }

        // Keep the existing quoted header for ASCII filenames.
        string escaped = sanitized
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
        return $"attachment; filename=\"{escaped}\"";
    }

    /// <summary>
    ///     Parses "bytes=start-end" (inclusive). Returns null if header is missing, invalid, or out of range.
    /// </summary>
    private static (long Start, long End)? ParseRange(string? rangeHeader, long totalLength)
    {
        if (string.IsNullOrWhiteSpace(rangeHeader) || totalLength <= 0)
            return null;

        string value = rangeHeader.Trim();
        if (!value.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
            return null;

        string spec = value["bytes=".Length..].Trim();
        int dash = spec.IndexOf('-');
        if (dash < 0)
            return null;

        string startStr = spec[..dash].Trim();
        string endStr = spec[(dash + 1)..].Trim();

        if (string.IsNullOrEmpty(startStr) && string.IsNullOrEmpty(endStr))
            return null;

        long start, end;

        if (string.IsNullOrEmpty(startStr))
        {
            // suffix: bytes=-N means last N bytes
            if (!long.TryParse(endStr, out long suffix) || suffix <= 0)
                return null;
            start = Math.Max(0, totalLength - suffix);
            end = totalLength - 1;
        }
        else if (string.IsNullOrEmpty(endStr))
        {
            // open-ended: bytes=start-
            if (!long.TryParse(startStr, out start) || start < 0)
                return null;
            end = totalLength - 1;
        }
        else
        {
            if (!long.TryParse(startStr, out start) || !long.TryParse(endStr, out end))
                return null;
            if (start < 0 || end < start)
                return null;
            if (end >= totalLength)
                end = totalLength - 1;
        }

        if (start >= totalLength)
            return null;

        return (start, end);
    }
}
