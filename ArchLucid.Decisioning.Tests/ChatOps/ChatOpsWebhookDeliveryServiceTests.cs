using System.Reflection;

using ArchLucid.Notifications;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Decisioning.Tests.ChatOps;

[Trait("Category", "Unit")]
public sealed class ChatOpsWebhookDeliveryServiceTests
{
    [Fact]
    public async Task DeliverAsync_slack_forwards_absolute_uri_and_json_text_field()
    {
        Mock<IWebhookPoster> poster = new();
        string? capturedUrl = null;
        object? capturedBody = null;

        poster.Setup(p =>
                p.PostJsonAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>(), It.IsAny<WebhookPostOptions?>()))
            .Callback<string, object, CancellationToken, WebhookPostOptions?>((u, b, _, _) =>
            {
                capturedUrl = u;
                capturedBody = b;
            })
            .Returns(Task.CompletedTask);

        ChatOpsWebhookDeliveryService sut = CreateSut(poster.Object);
        ChatOpsWebhookMessage msg = new()
        {
            Title = "Hello",
            Body = "World",
            SupportingParagraph = null,
            SeverityLabel = null,
        };

        WebhookPostOptions opts = new() { TenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee") };

        const string slackUrl = "https://hooks.slack.com/services/FAKE/WIRING/TESTS";

        using CancellationTokenSource cancellation = new();
        CancellationToken token = cancellation.Token;
        await sut.DeliverAsync(ChatOpsWebhookTarget.Slack, slackUrl, msg, token, opts);

        capturedUrl.Should().Be(slackUrl);

        string text = GetStringProperty(capturedBody!, "text");

        text.Should().Contain("*Hello*");
        text.Should().Contain("World");

        poster.Verify(
            p => p.PostJsonAsync(slackUrl, It.IsAny<object>(), token, opts),
            Times.Once);
    }

    [Fact]
    public async Task DeliverAsync_teams_posts_title_and_text_fields()
    {
        Mock<IWebhookPoster> poster = new();
        object? capturedBody = null;

        poster.Setup(p =>
                p.PostJsonAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>(), It.IsAny<WebhookPostOptions?>()))
            .Callback<string, object, CancellationToken, WebhookPostOptions?>((_, b, _, _) =>
                capturedBody = b)
            .Returns(Task.CompletedTask);

        ChatOpsWebhookDeliveryService sut = CreateSut(poster.Object);
        ChatOpsWebhookMessage msg = new()
        {
            SeverityLabel = "Info",
            Title = "Runs",
            SupportingParagraph = "Line a",
            Body = "Line b",
        };

        await sut.DeliverAsync(
            ChatOpsWebhookTarget.Teams,
            "https://outlook.office.com/webhook/fake-incoming-hook",
            msg,
            CancellationToken.None);

        GetStringProperty(capturedBody!, "title").Should().Be("[Info] Runs");

        GetStringProperty(capturedBody!, "text").Should().Contain("Line a");

        GetStringProperty(capturedBody!, "text").Should().Contain("Line b");
    }

    private static ChatOpsWebhookDeliveryService CreateSut(IWebhookPoster poster)
    {
        Mock<IOptionsMonitor<ChatOpsIncomingWebhooksOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new ChatOpsIncomingWebhooksOptions());

        return new ChatOpsWebhookDeliveryService(poster, options.Object, TimeProvider.System);
    }

    private static string GetStringProperty(object target, string propertyName)
    {
        PropertyInfo? prop = target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);

        prop.Should().NotBeNull();
        object? value = prop.GetValue(target);

        value.Should().NotBeNull();

        return value.ToString()!;
    }
}
