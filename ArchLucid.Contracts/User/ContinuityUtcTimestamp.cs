using System.Globalization;

namespace ArchLucid.Contracts.User;

/// <summary>Writes continuity instants in one UTC representation across hosts.</summary>
internal static class ContinuityUtcTimestamp
{
    internal static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        const DateTimeStyles utc = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;

        // Read the wire form independently of the host, then preserve the interpretation
        // of localized legacy values on the host that can read them.
        if (!DateTimeOffset.TryParseExact(value.Trim(), "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
                CultureInfo.InvariantCulture, utc, out DateTimeOffset parsed)
            && !DateTimeOffset.TryParse(value, CultureInfo.CurrentCulture, utc, out parsed)
            && !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, utc, out parsed))
            return null;

        return parsed.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture);
    }
}
