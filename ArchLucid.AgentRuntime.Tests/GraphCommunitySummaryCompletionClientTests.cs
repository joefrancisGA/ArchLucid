using ArchLucid.AgentRuntime.Batch;
using ArchLucid.Contracts.Abstractions.Agents;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Configuration;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class GraphCommunitySummaryCompletionClientTests
{
    [Fact]
    public async Task Canceled_empty_context_is_not_reported_as_a_completed_summary()
    {
        Mock<IAgentTierCompletionRouter> router = new(MockBehavior.Strict);
        Mock<IBatchAgentCompletionClient> batch = new(MockBehavior.Strict);
        GraphCommunitySummaryCompletionClient client = CreateClient(false, router.Object, batch.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.SummarizeCommunityAsync("", new CancellationToken(canceled: true)));

        router.VerifyNoOtherCalls();
        batch.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Summary_returned_after_cancellation_is_not_published(bool useBatch)
    {
        using CancellationTokenSource cancellation = new();
        Mock<IAgentCompletionClient> synchronous = new(MockBehavior.Strict);
        Mock<IAgentTierCompletionRouter> router = new(MockBehavior.Strict);
        Mock<IBatchAgentCompletionClient> batch = new(MockBehavior.Strict);
        if (useBatch)
        {
            batch.Setup(c => c.RunChatCompletionsBatchAsync(It.IsAny<IReadOnlyList<BatchChatCompletionItem>>(), cancellation.Token))
                .Returns(() =>
                {
                    cancellation.Cancel();
                    return Task.FromResult<(IReadOnlyList<BatchChatCompletionResult>, BatchAgentCompletionRunSummary)>((
                        [new() { CustomId = "test-id", AssistantText = "late summary" }],
                        new() { BatchJobId = "test-job", RequestCount = 1 }));
                });
        }
        else
        {
            router.Setup(c => c.ResolveForAgent(AgentType.Topology, LlmModelTier.Economy))
                .Returns((synchronous.Object, LlmModelTier.Economy));
            synchronous.Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), "community", 500, 0.1f, cancellation.Token))
                .Returns(() =>
                {
                    cancellation.Cancel();
                    return Task.FromResult("late summary");
                });
        }
        GraphCommunitySummaryCompletionClient client = CreateClient(useBatch, router.Object, batch.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.SummarizeCommunityAsync("community", cancellation.Token));

        if (useBatch)
            router.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Canceled_batch_failure_does_not_start_a_synchronous_call()
    {
        using CancellationTokenSource cancellation = new();
        Mock<IAgentTierCompletionRouter> router = new(MockBehavior.Strict);
        Mock<IBatchAgentCompletionClient> batch = new(MockBehavior.Strict);
        batch.Setup(c => c.RunChatCompletionsBatchAsync(It.IsAny<IReadOnlyList<BatchChatCompletionItem>>(), cancellation.Token))
            .Returns(() =>
            {
                cancellation.Cancel();
                return Task.FromException<(IReadOnlyList<BatchChatCompletionResult>, BatchAgentCompletionRunSummary)>(
                    new InvalidOperationException("Batch result unavailable."));
            });
        GraphCommunitySummaryCompletionClient client = CreateClient(true, router.Object, batch.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.SummarizeCommunityAsync("community", cancellation.Token));

        router.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Uncanceled_completion_failure_still_returns_source_fallback()
    {
        Mock<IAgentCompletionClient> synchronous = new(MockBehavior.Strict);
        Mock<IAgentTierCompletionRouter> router = new(MockBehavior.Strict);
        Mock<IBatchAgentCompletionClient> batch = new(MockBehavior.Strict);
        router.Setup(c => c.ResolveForAgent(AgentType.Topology, LlmModelTier.Economy))
            .Returns((synchronous.Object, LlmModelTier.Economy));
        synchronous.Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), "community", 500, 0.1f, CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("Completion unavailable."));
        GraphCommunitySummaryCompletionClient client = CreateClient(false, router.Object, batch.Object);

        Assert.Equal("community", await client.SummarizeCommunityAsync("community", CancellationToken.None));
    }

    private static GraphCommunitySummaryCompletionClient CreateClient(
        bool useBatch,
        IAgentTierCompletionRouter router,
        IBatchAgentCompletionClient batch)
    {
        Mock<IOptionsMonitor<LlmBatchOptions>> options = new();
        options.SetupGet(c => c.CurrentValue).Returns(new LlmBatchOptions
        {
            Enabled = useBatch,
            RouteManifestSummarization = useBatch,
        });
        Mock<ILlmBatchRoutingContext> routing = new();
        routing.SetupGet(c => c.UseBatchPath).Returns(useBatch);
        return new GraphCommunitySummaryCompletionClient(
            router, batch, options.Object, routing.Object, NullLogger<GraphCommunitySummaryCompletionClient>.Instance);
    }
}
