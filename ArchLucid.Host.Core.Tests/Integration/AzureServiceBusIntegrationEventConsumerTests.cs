using ArchLucid.Core.Integration;
using ArchLucid.Host.Core.Integration;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Core.Tests.Integration;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AzureServiceBusIntegrationEventConsumerTests
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StopAsync_disposes_processor_then_client_even_when_host_wait_is_canceled(bool canceled)
    {
        Mock<ServiceBusProcessor> processor = new();
        Mock<ServiceBusClient> client = new("Endpoint=sb://localhost/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=");
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<string> disposalOrder = [];
        processor.Setup(p => p.StartProcessingAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                started.SetResult();
                return Task.CompletedTask;
            });
        // The legacy shutdown override passed the host wait token into this SDK method.
        processor.Setup(p => p.StopProcessingAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => ct.IsCancellationRequested ? Task.FromCanceled(ct) : Task.CompletedTask);
        // In the pinned SDK, processor DisposeAsync delegates to the virtual CloseAsync.
        processor.Setup(p => p.CloseAsync(CancellationToken.None)).Callback(() => disposalOrder.Add("processor")).Returns(Task.CompletedTask);
        client.Setup(c => c.DisposeAsync()).Callback(() => disposalOrder.Add("client")).Returns(ValueTask.CompletedTask);

        using AzureServiceBusIntegrationEventConsumer consumer = CreateConsumer(client, processor);
        await consumer.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TestTimeout);

        await consumer.StopAsync(new CancellationToken(canceled)).WaitAsync(TestTimeout);
        await consumer.ExecuteTask!.WaitAsync(TestTimeout);

        Assert.Equal(new[] { "processor", "client" }, disposalOrder);
    }

    [Fact]
    public async Task StopAsync_disposes_both_resources_when_cancellation_interrupts_processor_startup()
    {
        Mock<ServiceBusProcessor> processor = new();
        Mock<ServiceBusClient> client = new();
        TaskCompletionSource starting = new(TaskCreationOptions.RunContinuationsAsynchronously);
        processor.Setup(p => p.StartProcessingAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) =>
            {
                starting.SetResult();
                return Task.Delay(Timeout.Infinite, ct);
            });
        processor.Setup(p => p.CloseAsync(CancellationToken.None)).Returns(Task.CompletedTask);
        client.Setup(c => c.DisposeAsync()).Returns(ValueTask.CompletedTask);

        using AzureServiceBusIntegrationEventConsumer consumer = CreateConsumer(client, processor);
        await consumer.StartAsync(CancellationToken.None);
        await starting.Task.WaitAsync(TestTimeout);

        await consumer.StopAsync(CancellationToken.None).WaitAsync(TestTimeout);

        Assert.True(consumer.ExecuteTask!.IsCanceled);
        processor.Verify(p => p.CloseAsync(CancellationToken.None), Times.Once);
        client.Verify(c => c.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task StopAsync_still_disposes_client_when_processor_disposal_fails()
    {
        Mock<ServiceBusProcessor> processor = new();
        Mock<ServiceBusClient> client = new();
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        InvalidOperationException disposalError = new("Processor close failed.");
        processor.Setup(p => p.StartProcessingAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                started.SetResult();
                return Task.CompletedTask;
            });
        processor.Setup(p => p.CloseAsync(CancellationToken.None)).Returns(Task.FromException(disposalError));
        client.Setup(c => c.DisposeAsync()).Returns(ValueTask.CompletedTask);

        using AzureServiceBusIntegrationEventConsumer consumer = CreateConsumer(client, processor);
        await consumer.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TestTimeout);

        await consumer.StopAsync(CancellationToken.None).WaitAsync(TestTimeout);
        InvalidOperationException observed = await Assert.ThrowsAsync<InvalidOperationException>(
            () => consumer.ExecuteTask!.WaitAsync(TestTimeout));

        Assert.Same(disposalError, observed);
        client.Verify(c => c.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task Host_stop_timeout_does_not_close_client_while_processor_drains()
    {
        Mock<ServiceBusProcessor> processor = new();
        Mock<ServiceBusClient> client = new();
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource closing = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
        processor.Setup(p => p.StartProcessingAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                started.SetResult();
                return Task.CompletedTask;
            });
        // Hold disposal open as if the SDK were waiting for an in-flight message handler.
        processor.Setup(p => p.CloseAsync(CancellationToken.None))
            .Returns(() =>
            {
                closing.SetResult();
                return drained.Task;
            });
        client.Setup(c => c.DisposeAsync()).Returns(ValueTask.CompletedTask);
        using AzureServiceBusIntegrationEventConsumer consumer = CreateConsumer(client, processor);
        using CancellationTokenSource hostWait = new();
        await consumer.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TestTimeout);
        try
        {
            Task stop = consumer.StopAsync(hostWait.Token);
            await closing.Task.WaitAsync(TestTimeout);
            Assert.False(stop.IsCompleted);
            hostWait.Cancel();
            await stop.WaitAsync(TestTimeout);
            Assert.False(consumer.ExecuteTask!.IsCompleted);
            client.Verify(c => c.DisposeAsync(), Times.Never);
        }
        finally
        {
            drained.TrySetResult();
        }

        await consumer.ExecuteTask!.WaitAsync(TestTimeout);
        processor.Verify(p => p.CloseAsync(CancellationToken.None), Times.Once);
        client.Verify(c => c.DisposeAsync(), Times.Once);
    }

    private static AzureServiceBusIntegrationEventConsumer CreateConsumer(
        Mock<ServiceBusClient> client,
        Mock<ServiceBusProcessor> processor)
    {
        client.Setup(c => c.CreateProcessor("events", "worker", It.IsAny<ServiceBusProcessorOptions>()))
            .Returns(processor.Object);
        Mock<IOptionsMonitor<IntegrationEventsOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new IntegrationEventsOptions
        {
            ConsumerEnabled = true,
            QueueOrTopicName = "events",
            SubscriptionName = "worker",
            ServiceBusFullyQualifiedNamespace = "example.servicebus.windows.net",
        });

        return new AzureServiceBusIntegrationEventConsumer(
            [], options.Object, NullLogger<AzureServiceBusIntegrationEventConsumer>.Instance, (_, _, _) => client.Object);
    }
}
