using ArchLucid.Notifications;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Notifications.Tests;

internal static class ChatOpsWebhookDeliveryServiceTestSupport
{
    internal static ChatOpsWebhookDeliveryService Create(
        IWebhookPoster poster,
        ChatOpsIncomingWebhooksOptions? options = null,
        TimeProvider? timeProvider = null) =>
        new(
            poster,
            CreateOptionsMonitor(options ?? new ChatOpsIncomingWebhooksOptions()),
            timeProvider ?? TimeProvider.System);

    private static IOptionsMonitor<ChatOpsIncomingWebhooksOptions> CreateOptionsMonitor(ChatOpsIncomingWebhooksOptions options)
    {
        Mock<IOptionsMonitor<ChatOpsIncomingWebhooksOptions>> monitor = new();
        monitor.Setup(m => m.CurrentValue).Returns(options);

        return monitor.Object;
    }
}