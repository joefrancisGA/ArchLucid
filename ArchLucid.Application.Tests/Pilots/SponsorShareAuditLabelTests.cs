using ArchLucid.Application.Pilots;

namespace ArchLucid.Application.Tests.Pilots;

[Trait("Category", "Unit")]
public sealed class SponsorShareAuditLabelTests
{
    [Fact]
    public void CapSponsorShareAuditLabel_never_splits_a_supplementary_scalar()
    {
        string prefix = new('a', 63);
        Assert.Equal(prefix, PilotsApplicationService.CapSponsorShareAuditLabel(prefix + "\U0001F4CE draft"));
    }

    [Fact]
    public void CapSponsorShareAuditLabel_keeps_a_complete_scalar_at_the_boundary()
    {
        string prefix = new string('a', 62) + "\U0001F4CE";
        Assert.Equal(prefix, PilotsApplicationService.CapSponsorShareAuditLabel(prefix + " draft"));
    }
}
