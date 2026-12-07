using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace ArchLucid.Api;

/// <summary>
///     Returns file content with single byte-range support (RFC 9110).
///     Returns 206 for satisfiable ranges and 416 for unsatisfiable ranges on nonempty files.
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
        long totalLength = fileContents.LongLength;
        (long Start, long End)? range = ParseRange(request.Headers.Range, totalLength, out bool unsatisfiable);
        if (unsatisfiable)
        {
            response.StatusCode = StatusCodes.Status416RangeNotSatisfiable;
            response.Headers.ContentRange = $"bytes */{totalLength}";
            response.ContentLength = 0;
            return;
        }

        response.Headers.ContentDisposition = BuildContentDisposition(fileDownloadName);
        if (totalLength == 0)
        {
            response.ContentLength = 0;
            response.StatusCode = StatusCodes.Status200OK;
            response.ContentType = contentType;
            return;
        }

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
    ///     Parses a single byte range. Distinguishes unsatisfiable ranges from ignored headers.
    /// </summary>
    private static (long Start, long End)? ParseRange(string? rangeHeader, long totalLength, out bool unsatisfiable)
    {
        unsatisfiable = false;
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
            if (!long.TryParse(endStr, out long suffix) || suffix < 0)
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
        {
            unsatisfiable = true;
            return null;
        }

        return (start, end);
    }
}
