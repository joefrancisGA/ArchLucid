using ArchLucid.Contracts.Common;
using ArchLucid.Core.Configuration;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Suite", "Core")]
public sealed class EvidenceSummarizationServiceRoutingTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SummarizeAsync_returns_original_evidence_when_router_cannot_supply_a_client(bool lazyFactoryFails)
    {
        InvalidOperationException failure = new("Economy tier is unavailable.");
        EvidenceSummarizationService service = CreateService(lazyFactoryFails
            ? () => throw failure
            : () => new TestTierRouter(() => throw failure));

        const string evidence = "original evidence";
        string summary = await service.SummarizeAsync(evidence, 100, AgentType.Topology);

        Assert.Equal(evidence, summary);
    }

    [Fact]
    public async Task SummarizeAsync_propagates_caller_cancellation_during_routing()
    {
        using CancellationTokenSource caller = new();
        EvidenceSummarizationService service = CreateService(() => new TestTierRouter(() =>
        {
            caller.Cancel();
            caller.Token.ThrowIfCancellationRequested();
            throw new InvalidOperationException("Expected caller cancellation.");
        }));

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.SummarizeAsync("original evidence", 100, AgentType.Topology, caller.Token));

        Assert.Equal(caller.Token, error.CancellationToken);
    }

    private static EvidenceSummarizationService CreateService(Func<IAgentTierCompletionRouter> factory) =>
        new(new Lazy<IAgentTierCompletionRouter>(factory), new EnabledOptions(), NullLogger<EvidenceSummarizationService>.Instance);

    private sealed class TestTierRouter(Func<IAgentCompletionClient> resolve) : IAgentTierCompletionRouter
    {
        public IAgentCompletionClient DefaultCompletionClient => resolve();

        public (IAgentCompletionClient Client, LlmModelTier ResolvedTier) ResolveForAgent(
            AgentType agentType, LlmModelTier? taskTierOverride) =>
            (resolve(), LlmModelTier.Economy);

        public (IAgentCompletionClient Client, LlmModelTier ResolvedTier) ResolveForAgentTypeName(
            string agentTypeName, LlmModelTier? taskTierOverride) =>
            (resolve(), LlmModelTier.Economy);
    }

    private sealed class EnabledOptions : IOptionsMonitor<EvidenceSummarizationOptions>
    {
        public EvidenceSummarizationOptions CurrentValue { get; } = new() { Enabled = true };

        public EvidenceSummarizationOptions Get(string? name) => CurrentValue;

        public IDisposable? OnChange(Action<EvidenceSummarizationOptions, string?> listener) => null;
    }
}
