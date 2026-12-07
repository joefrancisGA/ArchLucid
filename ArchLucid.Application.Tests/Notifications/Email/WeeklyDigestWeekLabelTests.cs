using System.Globalization;

using ArchLucid.Application.Notifications.Email;

namespace ArchLucid.Application.Tests.Notifications.Email;

[Trait("Category", "Unit")]
public sealed class WeeklyDigestWeekLabelTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("th-TH")]
    public void Format_keeps_gregorian_dates_aligned_with_the_iso_week(string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            DateTime monday = new(2025, 12, 29, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal(
                "2025-12-29–2026-01-04 UTC (ISO week 2026-W01)",
                WeeklyDigestWeekLabel.Format(monday, monday.AddDays(7)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
