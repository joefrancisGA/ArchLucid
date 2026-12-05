using ArchLucid.AgentRuntime;
using ArchLucid.Contracts.Abstractions.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Retrieval;
using ArchLucid.Retrieval.Agentic;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Suite", "Core")]
public sealed class AgenticRetrievalCompletionClientTests
{
    [Fact]
    public async Task RewriteQueryAsync_when_completion_exceeds_expansion_budget_falls_back_to_heuristic()
    {
        AgenticRetrievalCompletionClient sut = CreateSut(
            new DelayingCompletionClient(TimeSpan.FromSeconds(30)),
            new AdvancedRetrievalOptions { ExpansionTimeoutSeconds = 1 });

        string result = await sut.RewriteQueryAsync("topology services", CancellationToken.None);

        result.Should().Be(AgenticRetrievalHeuristics.RewriteQuery("topology services"));
    }

    [Fact]
    public async Task RewriteQueryAsync_when_caller_cancels_propagates_operation_canceled()
    {
        AgenticRetrievalCompletionClient sut = CreateSut(
            new DelayingCompletionClient(TimeSpan.FromSeconds(30)),
            new AdvancedRetrievalOptions { ExpansionTimeoutSeconds = 30 });

        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        Func<Task> act = () => sut.RewriteQueryAsync("topology services", cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task RewriteQueryAsync_when_provider_ignores_expansion_deadline_discards_late_completion()
    {
        AgenticRetrievalCompletionClient sut = CreateSut(
            new IgnoringCancellationCompletionClient(async _ =>
            {
                await Task.Delay(TimeSpan.FromMilliseconds(1250));
                return "provider-result-after-deadline";
            }),
            new AdvancedRetrievalOptions { ExpansionTimeoutSeconds = 1 });

        string result = await sut.RewriteQueryAsync("topology services", CancellationToken.None);

        result.Should().Be(AgenticRetrievalHeuristics.RewriteQuery("topology services"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RewriteQueryAsync_when_provider_ignores_caller_cancellation_propagates_it(bool throwsLateError)
    {
        using CancellationTokenSource caller = new();
        AgenticRetrievalCompletionClient sut = CreateSut(
            new IgnoringCancellationCompletionClient(_ =>
            {
                caller.Cancel();
                return throwsLateError
                    ? Task.FromException<string>(new InvalidOperationException("late provider error"))
                    : Task.FromResult("late provider result");
            }),
            new AdvancedRetrievalOptions { ExpansionTimeoutSeconds = 30 });

        Func<Task> invoke = () => sut.RewriteQueryAsync("topology services", caller.Token);

        await invoke.Should().ThrowAsync<OperationCanceledException>();
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("\"summary\"")]
    [InlineData("{")]
    public async Task CritiqueRetrievalAsync_when_model_does_not_return_an_object_uses_heuristics(string modelReply)
    {
        AgenticRetrievalCompletionClient sut = CreateSut(
            new IgnoringCancellationCompletionClient(_ => Task.FromResult(modelReply)),
            new AdvancedRetrievalOptions());

        RetrievalCritiqueVerdict result = await sut.CritiqueRetrievalAsync(
            "topology services", [], CancellationToken.None);

        result.IsSufficient.Should().BeFalse();
        result.RefinedQueryText.Should().Be("topology services — additional architecture evidence");
    }

    [Fact]
    public async Task CritiqueRetrievalAsync_when_model_returns_an_object_preserves_its_verdict()
    {
        AgenticRetrievalCompletionClient sut = CreateSut(
            new IgnoringCancellationCompletionClient(_ =>
                Task.FromResult("""{"isSufficient":false,"refinedQueryText":"service inventory"}""")),
            new AdvancedRetrievalOptions());

        RetrievalCritiqueVerdict result = await sut.CritiqueRetrievalAsync(
            "topology services", [], CancellationToken.None);

        result.IsSufficient.Should().BeFalse();
        result.RefinedQueryText.Should().Be("service inventory");
    }

    private static AgenticRetrievalCompletionClient CreateSut(
        IAgentCompletionClient inner,
        AdvancedRetrievalOptions options)
    {
        Mock<IAgentTierCompletionRouter> router = new(MockBehavior.Strict);
        router.Setup(x => x.ResolveForAgent(AgentType.Topology, LlmModelTier.Economy))
            .Returns((inner, LlmModelTier.Economy));

        return new AgenticRetrievalCompletionClient(
            router.Object,
            new MockOptionsMonitor<AdvancedRetrievalOptions>(options),
            NullLogger<AgenticRetrievalCompletionClient>.Instance);
    }

    private sealed class IgnoringCancellationCompletionClient(
        Func<CancellationToken, Task<string>> completion) : IAgentCompletionClient
    {
        public LlmProviderDescriptor Descriptor => LlmProviderDescriptor.ForOffline("test", "noncooperative");

        public Task<string> CompleteJsonAsync(
            string systemPrompt,
            string userPrompt,
            int? maxTokens = null,
            float? temperature = null,
            CancellationToken cancellationToken = default) =>
            completion(cancellationToken);
    }

    private sealed class DelayingCompletionClient(TimeSpan delay) : IAgentCompletionClient
    {
        public LlmProviderDescriptor Descriptor => LlmProviderDescriptor.ForOffline("delay", "delay");

        public async Task<string> CompleteJsonAsync(
            string systemPrompt,
            string userPrompt,
            int? maxTokens = null,
            float? temperature = null,
            CancellationToken cancellationToken = default)
        {
            await Task.Delay(delay, cancellationToken);

            return "delayed-llm";
        }
    }

    private sealed class MockOptionsMonitor<T>(T value) : IOptionsMonitor<T> where T : class
    {
        public T CurrentValue { get; } = value;

        public T Get(string? name) => CurrentValue;

        public IDisposable OnChange(Action<T, string?> listener) => NullDisposable.Instance;

        private sealed class NullDisposable : IDisposable
        {
            internal static readonly NullDisposable Instance = new();

            public void Dispose()
            {
            }
        }
    }
}
