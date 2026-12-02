using ArchLucid.Host.Core.Integration;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Host.Core.Tests.Integration;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AzureServiceBusIntegrationEventPublisherTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisposeAsync_closes_client_after_sender_even_when_sender_fails(bool senderFails)
    {
        Mock<ServiceBusClient> client = new();
        Mock<ServiceBusSender> sender = new();
        List<string> closeOrder = [];
        InvalidOperationException closeError = new("Sender close failed.");
        sender.Setup(s => s.DisposeAsync())
            .Callback(() => closeOrder.Add("sender"))
            .Returns(senderFails ? ValueTask.FromException(closeError) : ValueTask.CompletedTask);
        client.Setup(c => c.DisposeAsync())
            .Callback(() => closeOrder.Add("client"))
            .Returns(ValueTask.CompletedTask);
        AzureServiceBusIntegrationEventPublisher publisher = new(
            client.Object, sender.Object, NullLogger<AzureServiceBusIntegrationEventPublisher>.Instance);

        if (senderFails)
        {
            InvalidOperationException actual = await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await publisher.DisposeAsync());
            Assert.Same(closeError, actual);
        }
        else
        {
            await publisher.DisposeAsync();
        }

        Assert.Equal(new[] { "sender", "client" }, closeOrder);
    }
}
