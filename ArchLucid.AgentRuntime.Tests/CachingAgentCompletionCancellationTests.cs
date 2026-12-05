using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CachingAgentCompletionCancellationTests
{
    private const string Response = "{\"result\":true}";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Canceled_cache_read_cannot_return_value_or_start_provider(bool hit)
    {
        using CancellationTokenSource caller = new();
        Mock<ILlmCompletionResponseStore> store = new(MockBehavior.Strict);
        store.Setup(x => x.TryGetAsync(It.IsAny<string>(), caller.Token)).Returns(() =>
        {
            caller.Cancel();
            return Task.FromResult(hit ? Response : null);
        });
        Mock<IAgentCompletionClient> inner = new(MockBehavior.Strict);
        CachingAgentCompletionClient client = Create(inner.Object, store.Object, enabled: true);

        OperationCanceledException canceled = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.CompleteJsonAsync("system", "user", cancellationToken: caller.Token));

        Assert.Equal(caller.Token, canceled.CancellationToken);
        inner.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Canceled_late_completion_cannot_be_returned_or_cached(bool enabled)
    {
        using CancellationTokenSource caller = new();
        Mock<ILlmCompletionResponseStore> store = new(MockBehavior.Strict);
        if (enabled)
            store.Setup(x => x.TryGetAsync(It.IsAny<string>(), caller.Token))
                .Returns(Task.FromResult<string?>(null));
        Mock<IAgentCompletionClient> inner = new(MockBehavior.Strict);
        inner.Setup(x => x.CompleteJsonAsync("system", "user", null, null, caller.Token)).Returns(() =>
        {
            caller.Cancel();
            return Task.FromResult(Response);
        });
        CachingAgentCompletionClient client = Create(inner.Object, store.Object, enabled);

        OperationCanceledException canceled = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.CompleteJsonAsync("system", "user", cancellationToken: caller.Token));

        Assert.Equal(caller.Token, canceled.CancellationToken);
        store.Verify(x => x.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Active_completion_is_stored_and_reused()
    {
        using MemoryLlmCompletionResponseStore store = new(8);
        Mock<IAgentCompletionClient> inner = new(MockBehavior.Strict);
        inner.Setup(x => x.CompleteJsonAsync("system", "user", null, null, CancellationToken.None))
            .ReturnsAsync(Response);
        CachingAgentCompletionClient client = Create(inner.Object, store, enabled: true);

        Assert.Equal(Response, await client.CompleteJsonAsync("system", "user"));
        Assert.Equal(Response, await client.CompleteJsonAsync("system", "user"));
        inner.Verify(x => x.CompleteJsonAsync("system", "user", null, null, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Pre_canceled_stream_does_not_read_the_cache()
    {
        using CancellationTokenSource caller = new();
        caller.Cancel();
        Mock<ILlmCompletionResponseStore> store = new(MockBehavior.Strict);
        Mock<IAgentCompletionClient> inner = new(MockBehavior.Strict);
        CachingAgentCompletionClient client = Create(inner.Object, store.Object, enabled: true);
        await using IAsyncEnumerator<string> stream =
            client.StreamJsonAsync("system", "user", cancellationToken: caller.Token).GetAsyncEnumerator();

        OperationCanceledException canceled = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => { _ = await stream.MoveNextAsync(); });

        Assert.Equal(caller.Token, canceled.CancellationToken);
        store.VerifyNoOtherCalls();
        inner.VerifyNoOtherCalls();
    }

    private static CachingAgentCompletionClient Create(
        IAgentCompletionClient inner, ILlmCompletionResponseStore store, bool enabled)
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(x => x.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = Guid.NewGuid() });
        return new(inner, store, "deployment", enabled, true, TimeSpan.FromMinutes(1), scope.Object,
            NullLogger<CachingAgentCompletionClient>.Instance);
    }
}
