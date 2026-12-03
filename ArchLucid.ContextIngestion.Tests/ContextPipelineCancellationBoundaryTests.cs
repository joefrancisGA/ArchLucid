using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Interfaces;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.ContextIngestion.Services;
using ArchLucid.ContextIngestion.Summaries;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ContextPipelineCancellationBoundaryTests
{
    [Theory]
    [InlineData("before", 0, 0, 0)]
    [InlineData("fetch", 1, 0, 0)]
    [InlineData("normalize", 1, 1, 0)]
    [InlineData("delta", 1, 1, 1)]
    public async Task Cancellation_prevents_the_next_stage_and_a_completed_outcome(
        string stage, int fetches, int normalizations, int deltas)
    {
        using CancellationTokenSource source = new();
        Connector connector = new(source, stage);
        if (stage == "before")
            source.Cancel();

        DefaultConnectorPipelineOrchestrator pipeline = new(
            [new ConnectorDescriptor(1, connector)], new DefaultContextDeltaSummaryBuilder());

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            pipeline.RunStagesAsync(new ContextIngestionRequest { ProjectId = "fixture" }, null, source.Token));

        Assert.Equal(source.Token, error.CancellationToken);
        Assert.Equal(fetches, connector.Fetches);
        Assert.Equal(normalizations, connector.Normalizations);
        Assert.Equal(deltas, connector.Deltas);
    }


    [Fact]
    public async Task Forwards_callers_token_to_fetch_normalize_and_delta()
    {
        using CancellationTokenSource source = new();
        Connector connector = new(source, "never");
        DefaultConnectorPipelineOrchestrator pipeline = new(
            [new ConnectorDescriptor(1, connector)], new DefaultContextDeltaSummaryBuilder());

        await pipeline.RunStagesAsync(new ContextIngestionRequest { ProjectId = "fixture" }, null, source.Token);

        Assert.Collection(
            connector.StageTokens,
            fetch => Assert.Equal(source.Token, fetch),
            normalize => Assert.Equal(source.Token, normalize),
            delta => Assert.Equal(source.Token, delta));
    }

    private sealed class Connector(CancellationTokenSource source, string cancelAt) : IContextConnector
    {
        public string ConnectorType => "fixture";
        internal int Fetches { get; private set; }
        internal int Normalizations { get; private set; }
        internal int Deltas { get; private set; }
        internal List<CancellationToken> StageTokens { get; } = [];

        public Task<RawContextPayload> FetchAsync(ContextIngestionRequest request, CancellationToken ct)
        {
            Fetches++;
            StageTokens.Add(ct);
            if (cancelAt == "fetch")
                source.Cancel();
            return Task.FromResult(new RawContextPayload());
        }

        public Task<NormalizedContextBatch> NormalizeAsync(RawContextPayload payload, CancellationToken ct)
        {
            Normalizations++;
            StageTokens.Add(ct);
            if (cancelAt == "normalize")
                source.Cancel();
            return Task.FromResult(new NormalizedContextBatch());
        }

        public Task<ContextDelta> DeltaAsync(
            NormalizedContextBatch current, ContextSnapshot? previous, CancellationToken ct)
        {
            Deltas++;
            StageTokens.Add(ct);
            if (cancelAt == "delta")
                source.Cancel();
            return Task.FromResult(new ContextDelta());
        }
    }
}
