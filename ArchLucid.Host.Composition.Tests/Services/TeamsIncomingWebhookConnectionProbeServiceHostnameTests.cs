using ArchLucid.Host.Composition.Services;

using FluentAssertions;

namespace ArchLucid.Host.Composition.Tests.Services;

[Trait("Category", "Unit")]
public sealed class TeamsIncomingWebhookConnectionProbeServiceHostnameTests
{
    [Theory]
    [InlineData("https://prod-12.webhook.office.com/webhookb2/abc")]
    [InlineData("https://outlook.office.com/webhookb2/abc")]
    public void LooksLikeTeamsWebhookUrl_accepts_allowed_hosts(string url)
    {
        TeamsIncomingWebhookConnectionProbeService.LooksLikeTeamsWebhookUrl(url).Should().BeTrue();
    }

    [Theory]
    [InlineData("https://evilwebhook.office.com.attacker.net/hook")]
    [InlineData("https://notoffice.com/hook")]
    public void LooksLikeTeamsWebhookUrl_rejects_substring_spoof_hosts(string url)
    {
        TeamsIncomingWebhookConnectionProbeService.LooksLikeTeamsWebhookUrl(url).Should().BeFalse();
    }
}
