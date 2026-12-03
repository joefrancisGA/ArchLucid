using System.Reflection;

using ArchLucid.Notifications;

using FluentAssertions;

using Moq;

namespace ArchLucid.Notifications.Tests;

[Trait("Category", "Unit")]
public sealed class ChatOpsWebhookDeliveryServiceTeamsGovernanceTests
{
    [Fact]
    public async Task DeliverAsync_teams_without_signing_secret_uses_plain_title_text_card()
    {
        Mock<IWebhookPoster> poster = new();
        object? capturedBody = null;

        poster.Setup(p =>
                p.PostJsonAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>(), It.IsAny<WebhookPostOptions?>()))
            .Callback<string, object, CancellationToken, WebhookPostOptions?>((_, body, _, _) => capturedBody = body)
            .Returns(Task.CompletedTask);

        ChatOpsIncomingWebhooksOptions options = new()
        {
            TeamsActionSigningSecret = null,
            TeamsGovernanceInteractivityCallbackAbsoluteUri = "https://api.example.com/v1/integrations/webhooks/teams/interactivity",
        };

        ChatOpsWebhookDeliveryService sut = ChatOpsWebhookDeliveryServiceTestSupport.Create(poster.Object, options);

        ChatOpsWebhookMessage message = new()
        {
            Title = "Governance",
            Body = "Review me",
            ApprovalRequestId = "apr-1",
        };

        await sut.DeliverAsync(
            ChatOpsWebhookTarget.Teams,
            "https://outlook.office.com/webhook/TEST",
            message,
            CancellationToken.None);

        capturedBody.Should().NotBeNull();
        capturedBody!.GetType().GetProperty("potentialAction", BindingFlags.Public | BindingFlags.Instance)
            .Should()
            .BeNull();
        NotificationsTestPayloadAssert.GetStringProperty(capturedBody, "title").Should().Be("Governance");
    }

    [Fact]
    public async Task DeliverAsync_teams_with_secret_and_callback_emits_http_post_actions()
    {
        Mock<IWebhookPoster> poster = new();
        string? serialized = null;

        poster.Setup(p =>
                p.PostJsonAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>(), It.IsAny<WebhookPostOptions?>()))
            .Callback<string, object, CancellationToken, WebhookPostOptions?>((_, body, _, _) =>
                serialized = System.Text.Json.JsonSerializer.Serialize(body))
            .Returns(Task.CompletedTask);

        ChatOpsIncomingWebhooksOptions options = new()
        {
            TeamsActionSigningSecret = "secret-for-card",
            TeamsGovernanceInteractivityCallbackAbsoluteUri = "https://api.example.com/v1/integrations/webhooks/teams/interactivity",
        };

        ChatOpsWebhookDeliveryService sut = ChatOpsWebhookDeliveryServiceTestSupport.Create(poster.Object, options);

        ChatOpsWebhookMessage message = new()
        {
            Title = "Governance",
            Body = "Review me",
            ApprovalRequestId = "apr-teams-22",
        };

        await sut.DeliverAsync(
            ChatOpsWebhookTarget.Teams,
            "https://outlook.office.com/webhook/TEST",
            message,
            CancellationToken.None);

        serialized.Should().NotBeNullOrWhiteSpace();
        serialized.Should().Contain("HttpPOST");
        serialized.Should().Contain("Request changes");
        serialized.Should().Contain("https://api.example.com/v1/integrations/webhooks/teams/interactivity");
    }
}