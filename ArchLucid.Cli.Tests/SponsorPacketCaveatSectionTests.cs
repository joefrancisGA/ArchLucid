using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SponsorPacketCaveatSectionTests
{
    [Fact]
    public void Identical_caveats_retain_the_severity_of_their_own_sections()
    {
        const string limitations = """
            ## Context
            - Same caveat
            ## Hold
            - Same caveat
            ## Warning
            - Same caveat
            ## Appendix
            - Same caveat
            """;

        string brief = SponsorPacketBuyerDecisionBriefBuilder.Build(
            new SponsorPacketBuyerDecisionBriefBuilder.BriefInputs("run-a", null, null, limitations, null));
        string[] lines = brief.Split('\n', StringSplitOptions.TrimEntries);

        Assert.Single(lines, line => line == "- **HOLD:** Same caveat");
        Assert.Single(lines, line => line == "- **WARN:** Same caveat");
    }
}
