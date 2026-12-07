using ArchLucid.Core.Notifications.Teams;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Notifications.Teams;

[Trait("Category", "Unit")]
public sealed class TeamsWebhookHostnameTests
{
    [Theory]
    [InlineData("prod-12.webhook.office.com")]
    [InlineData("outlook.office.com")]
    public void IsTeamsWebhookHostname_accepts_allowed_suffix_hosts(string hostname)
    {
        TeamsWebhookHostname.IsTeamsWebhookHostname(hostname).Should().BeTrue();
    }

    [Theory]
    [InlineData("evilwebhook.office.com.attacker.net")]
    [InlineData("notoffice.com")]
    [InlineData("fake-office.com")]
    public void IsTeamsWebhookHostname_rejects_substring_spoof_hosts(string hostname)
    {
        TeamsWebhookHostname.IsTeamsWebhookHostname(hostname).Should().BeFalse();
    }
}
