using System.Globalization;

namespace ArchLucid.Application.Notifications.Email;

internal static class WeeklyDigestWeekLabel
{
    /// <summary>Formats the UTC reporting interval with the inclusive last day and its Gregorian ISO week.</summary>
    internal static string Format(DateTime startUtc, DateTime endUtcExclusive)
    {
        int isoYear = ISOWeek.GetYear(startUtc.Date);
        int isoWeek = ISOWeek.GetWeekOfYear(startUtc.Date);
        return FormattableString.Invariant(
            $"{startUtc:yyyy-MM-dd}–{endUtcExclusive.AddTicks(-1):yyyy-MM-dd} UTC (ISO week {isoYear}-W{isoWeek:00})");
    }
}
