using System.Net;
using System.Runtime.CompilerServices;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FallbackAgentCompletionStreamBoundaryTests
{
    private const string PartialReply = "{\"answer\":\"partial";
    private const string CompleteReply = "{\"answer\":\"complete\"}";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Failure_after_first_chunk_does_not_splice_another_provider(bool failInFirstFallback)
    {
        HttpRequestException failure = TransientFailure();
        ScriptedClient primary = failInFirstFallback
            ? new(chunk: null, TransientFailure())
            : new(PartialReply, failure);
        ScriptedClient firstFallback = failInFirstFallback
            ? new(PartialReply, failure)
            : new(CompleteReply, failure: null);
        ScriptedClient finalFallback = new(CompleteReply, failure: null);
        using FallbackAgentCompletionClient client = Create(primary, firstFallback, finalFallback);

        await using IAsyncEnumerator<string> stream = client.StreamJsonAsync("system", "user").GetAsyncEnumerator();
        Assert.True(await stream.MoveNextAsync());
        Assert.Equal(PartialReply, stream.Current);

        HttpRequestException thrown = await Assert.ThrowsAsync<HttpRequestException>(
            async () => { _ = await stream.MoveNextAsync(); });

        Assert.Same(failure, thrown);
        Assert.Equal(failInFirstFallback ? 1 : 0, firstFallback.StreamCalls);
        Assert.Equal(0, finalFallback.StreamCalls);
    }

    [Fact]
    public async Task Failure_before_first_chunk_still_allows_another_provider()
    {
        ScriptedClient primary = new(chunk: null, TransientFailure());
        ScriptedClient firstFallback = new(chunk: null, TransientFailure());
        ScriptedClient finalFallback = new(CompleteReply, failure: null);
        using FallbackAgentCompletionClient client = Create(primary, firstFallback, finalFallback);
        List<string> chunks = [];

        await foreach (string chunk in client.StreamJsonAsync("system", "user"))
            chunks.Add(chunk);

        Assert.Equal(CompleteReply, Assert.Single(chunks));
        Assert.Equal(1, primary.StreamCalls);
        Assert.Equal(1, firstFallback.StreamCalls);
        Assert.Equal(1, finalFallback.StreamCalls);
    }

    private static HttpRequestException TransientFailure() =>
        new("provider unavailable", null, HttpStatusCode.ServiceUnavailable);

    private static FallbackAgentCompletionClient Create(
        IAgentCompletionClient primary, params IAgentCompletionClient[] fallbacks) =>
        new(primary, fallbacks, NullLogger<FallbackAgentCompletionClient>.Instance);

    private sealed class ScriptedClient(string? chunk, HttpRequestException? failure) : IAgentStreamingCompletionClient
    {
        public LlmProviderDescriptor Descriptor => LlmProviderDescriptor.ForOffline("test", "stream");
        public int StreamCalls { get; private set; }

        public Task<string> CompleteJsonAsync(
            string systemPrompt,
            string userPrompt,
            int? maxTokens = null,
            float? temperature = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("Only streaming is exercised by this fixture.");

        public async IAsyncEnumerable<string> StreamJsonAsync(
            string systemPrompt,
            string userPrompt,
            int? maxTokens = null,
            float? temperature = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            StreamCalls++;
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();

            if (chunk is not null)
                yield return chunk;

            if (failure is not null)
                throw failure;
        }
    }
}
