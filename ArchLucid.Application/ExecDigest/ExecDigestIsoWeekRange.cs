using System.Globalization;

using ArchLucid.Application.Notifications.Email;

namespace ArchLucid.Application.ExecDigest;

/// <summary>Parses digest ISO-week idempotency keys into UTC week windows.</summary>
public static class ExecDigestIsoWeekRange
{
    public static (DateTime WeekStartUtcInclusive, DateTime WeekEndUtcExclusive) Parse(string isoWeekKey)
    {
        if (string.IsNullOrWhiteSpace(isoWeekKey))
            throw new ArgumentException("ISO week key is required.", nameof(isoWeekKey));

        string trimmed = WeeklyDigestIsoWeekIdempotencyKeyValidator.NormalizeOrThrow(isoWeekKey);
        int separatorIndex = trimmed.LastIndexOf("-W", StringComparison.Ordinal);
        if (separatorIndex <= 0 || separatorIndex + 2 >= trimmed.Length)
            throw new FormatException($"ISO week key '{trimmed}' is not in yyyy-Www format.");

        if (!int.TryParse(trimmed[..separatorIndex], NumberStyles.None, CultureInfo.InvariantCulture, out int isoYear)
            || isoYear is < 1 or > 9999)
            throw new FormatException($"ISO week key '{trimmed}' has an invalid year.");

        if (!int.TryParse(trimmed[(separatorIndex + 2)..], NumberStyles.None, CultureInfo.InvariantCulture, out int isoWeek)
            || isoWeek < 1 || isoWeek > ISOWeek.GetWeeksInYear(isoYear))
            throw new FormatException($"ISO week key '{trimmed}' has an invalid week.");

        DateTime weekStartUtc = DateTime.SpecifyKind(ISOWeek.ToDateTime(isoYear, isoWeek, DayOfWeek.Monday), DateTimeKind.Utc);
        return (weekStartUtc, weekStartUtc.AddDays(7));
    }
}
