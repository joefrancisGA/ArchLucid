using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryNsgApplicationSecurityGroupInboundDenyMatcherTests
{
    [Fact]
    public void HasInboundDenyTargetingApplicationSecurityGroups_matches_destination_asg_on_deny_rule()
    {
        const string asg =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/applicationSecurityGroups/app";
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            ["securityRules"] =
                "[{\"properties\":{\"direction\":\"Inbound\",\"access\":\"Deny\",\"destinationApplicationSecurityGroups\":[{\"id\":\"" + asg + "\"}]}}]",
        };

        bool matches = AzureInventoryNsgApplicationSecurityGroupInboundDenyMatcher
            .HasInboundDenyTargetingApplicationSecurityGroups(properties, [asg]);

        matches.Should().BeTrue();
    }
}