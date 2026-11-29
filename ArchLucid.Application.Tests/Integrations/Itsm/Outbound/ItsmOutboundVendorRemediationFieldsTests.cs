using System.Globalization;

using ArchLucid.Application.Integrations.Itsm.Outbound;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Integrations.Itsm.Outbound;

[Trait("Category", "Unit")]
public sealed class ItsmOutboundVendorRemediationFieldsTests
{
    [Fact]
    public void FormatJiraDueDate_uses_utc_calendar_date()
    {
        DateTimeOffset due = new(2026, 7, 15, 3, 30, 0, TimeSpan.Zero);

        ItsmOutboundVendorRemediationFields.FormatJiraDueDate(due).Should().Be("2026-07-15");
    }

    [Theory]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public void Vendor_due_dates_use_gregorian_utc_fields_under_other_calendars(string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            DateTimeOffset due = new(2026, 7, 15, 1, 30, 24, TimeSpan.FromHours(3));

            ItsmOutboundVendorRemediationFields.FormatJiraDueDate(due).Should().Be("2026-07-14");
            ItsmOutboundVendorRemediationFields.FormatServiceNowDueDate(due).Should().Be("2026-07-14 22:30:24");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Missing_due_dates_stay_unset_for_both_vendors()
    {
        ItsmOutboundVendorRemediationFields.FormatJiraDueDate(null).Should().BeNull();
        ItsmOutboundVendorRemediationFields.FormatServiceNowDueDate(null).Should().BeNull();
    }

    [Fact]
    public void LooksLikeJiraAccountId_accepts_opaque_account_ids()
    {
        ItsmOutboundVendorRemediationFields.LooksLikeJiraAccountId("712020:abcd1234-5678-90ab-cdef").Should().BeTrue();
        ItsmOutboundVendorRemediationFields.LooksLikeJiraAccountId("owner@example.com").Should().BeFalse();
    }
}
