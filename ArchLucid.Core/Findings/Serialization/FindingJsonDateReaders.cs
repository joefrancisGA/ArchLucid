using System.Globalization;
using System.Text.Json;

namespace ArchLucid.Core.Findings.Serialization;

internal static class FindingJsonDateReaders
{
    private static readonly string[] ReviewedAtFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
        "yyyy-MM-dd'T'HH:mmK",
        "yyyy-MM-dd HH:mm:ss.FFFFFFFK",
        "yyyy-MM-dd HH:mmK",
        "yyyy-MM-dd",
        "r",
    ];

    internal static bool TryReadReviewedAtUtc(JsonElement element, out DateTimeOffset value)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            string? raw = element.GetString();

            if (string.IsNullOrWhiteSpace(raw))
            {
                value = default;
                return false;
            }

            if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long unixMilliseconds))
                return TryFromUnixMilliseconds(unixMilliseconds, out value);

            return DateTimeOffset.TryParseExact(raw, ReviewedAtFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal, out value);
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out long numericUnixMilliseconds))
        {
            return TryFromUnixMilliseconds(numericUnixMilliseconds, out value);
        }

        value = default;

        return false;
    }
    // Untrusted external timestamps must never escape the TryRead contract as an
    // ArgumentOutOfRangeException. Both numeric and string paths share this guard.
    private static bool TryFromUnixMilliseconds(long milliseconds, out DateTimeOffset value)
    {
        if (milliseconds < DateTimeOffset.MinValue.ToUnixTimeMilliseconds()
            || milliseconds > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds())
        {
            value = default;
            return false;
        }

        value = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
        return true;
    }
}
