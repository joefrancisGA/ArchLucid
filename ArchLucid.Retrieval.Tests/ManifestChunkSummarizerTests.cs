using ArchLucid.Core.Billing;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Retrieval;
using ArchLucid.Retrieval.Chunking;
using ArchLucid.Retrieval.Models;
using ArchLucid.Retrieval.Summarization;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

using System.Net.Http;

namespace ArchLucid.Retrieval.Tests;

[Trait("Category", "Unit")]
public sealed class ManifestChunkSummarizerTests
{
    [Fact]
    public async Task MaybeSummarizeAsync_when_under_token_limit_does_not_call_summary_client()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 10_000);

        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("chunk-a", score: 0.9, text: "small manifest excerpt"),
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        result.Should().BeSameAs(hits);
        summaryClient.Verify(
            c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MaybeSummarizeAsync_when_over_token_limit_summarizes_lowest_score_manifest_chunks()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        string highText = new('x', 400);
        string lowText = new('y', 400);
        summaryClient
            .Setup(c => c.SummarizeChunkAsync(lowText, It.IsAny<CancellationToken>()))
            .ReturnsAsync("summary bullets");

        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 150);

        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("high", score: 0.95, text: highText),
            CreateManifestHit("low", score: 0.10, text: lowText),
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        result.Should().HaveCount(2);
        result.Single(hit => hit.ChunkId == "high").Text.Should().Be(highText);
        result.Single(hit => hit.ChunkId == "low").Text.Should().Be("[Summarized manifest chunk] summary bullets");
        summaryClient.Verify(
            c => c.SummarizeChunkAsync(lowText, It.IsAny<CancellationToken>()),
            Times.Once);
        summaryClient.Verify(
            c => c.SummarizeChunkAsync(highText, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MaybeSummarizeAsync_preserves_high_score_manifest_chunks_verbatim()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        summaryClient
            .Setup(c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("summary bullets");

        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 130);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("critical", score: 0.99, text: heavyText),
            CreateManifestHit("expendable", score: 0.05, text: heavyText),
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        result.Single(hit => hit.ChunkId == "critical").Text.Should().Be(heavyText);
        result.Single(hit => hit.ChunkId == "expendable").Text.Should().StartWith("[Summarized manifest chunk]");
    }

    [Fact]
    public async Task MaybeSummarizeAsync_whitespace_only_summary_still_includes_manifest_marker_prefix()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        summaryClient
            .Setup(c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("   \t  ");

        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 150);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("high", score: 0.95, text: heavyText),
            CreateManifestHit("low", score: 0.10, text: heavyText),
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        result.Single(hit => hit.ChunkId == "high").Text.Should().Be(heavyText);
        result.Single(hit => hit.ChunkId == "low").Text.Should().Be("[Summarized manifest chunk] ");
    }

    [Fact]
    public async Task MaybeSummarizeAsync_when_summary_client_throws_propagates_exception()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        summaryClient
            .Setup(c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("429"));

        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 150);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("high", score: 0.95, text: heavyText),
            CreateManifestHit("low", score: 0.10, text: heavyText),
        ];

        Func<Task> act = async () => await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task MaybeSummarizeAsync_does_not_summarize_non_manifest_corpus_hits()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 10);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            new RetrievalHit
            {
                ChunkId = "policy",
                DocumentId = "doc-policy",
                CorpusKind = nameof(CorpusKind.PolicyPack),
                SourceType = "PolicyPackRule",
                SourceId = "rule-1",
                Title = "rule-1",
                Text = heavyText,
                Score = 0.5,
            },
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        ManifestChunkSummarizer.EstimateTotalTokens(result).Should().BeLessThanOrEqualTo(10);
        summaryClient.Verify(
            c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MaybeSummarizeAsync_does_not_summarize_knowledge_graph_neighbor_hits()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        summaryClient
            .Setup(c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("summary");

        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 50);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("manifest-low", score: 0.10, text: heavyText),
            new RetrievalHit
            {
                ChunkId = "graph-neighbor",
                DocumentId = "doc-graph",
                CorpusKind = nameof(CorpusKind.KnowledgeGraphNode),
                SourceType = "KnowledgeGraphNodeNeighbor",
                SourceId = "neighbor",
                Title = "Neighbor",
                Text = "short graph neighbor context",
                Score = 0.80,
            },
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        result.Should().Contain(hit => hit.ChunkId == "graph-neighbor" && hit.Text == "short graph neighbor context");
        summaryClient.Verify(
            c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MaybeSummarizeAsync_trims_to_safe_token_limit_when_only_non_manifest_hits_exceed_budget()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 150);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            new RetrievalHit
            {
                ChunkId = "policy-high",
                DocumentId = "doc-policy",
                CorpusKind = nameof(CorpusKind.PolicyPack),
                SourceType = "PolicyPackRule",
                SourceId = "rule-high",
                Title = "rule-high",
                Text = heavyText,
                Score = 0.95,
            },
            new RetrievalHit
            {
                ChunkId = "policy-low",
                DocumentId = "doc-policy",
                CorpusKind = nameof(CorpusKind.PolicyPack),
                SourceType = "PolicyPackRule",
                SourceId = "rule-low",
                Title = "rule-low",
                Text = heavyText,
                Score = 0.10,
            },
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        ManifestChunkSummarizer.EstimateTotalTokens(result).Should().BeLessThanOrEqualTo(150);
        result.Should().HaveCountLessThan(2);
        summaryClient.Verify(
            c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MaybeSummarizeAsync_when_disabled_returns_hits_unchanged()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        IOptionsMonitor<ManifestChunkSummarizationOptions> options =
            new MockOptionsMonitor<ManifestChunkSummarizationOptions>(
                new ManifestChunkSummarizationOptions
                {
                    Enabled = false,
                    SafeTokenLimit = 10,
                });

        ManifestChunkSummarizer sut = new(summaryClient.Object, options);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("only", score: 0.5, text: heavyText),
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        result.Should().BeSameAs(hits);
        summaryClient.Verify(
            c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MaybeSummarizeAsync_summarizes_selected_prefix_in_parallel()
    {
        int inFlight = 0;
        int maxInFlight = 0;
        object gate = new();

        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        summaryClient
            .Setup(c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(async (string _, CancellationToken ct) =>
            {
                lock (gate)
                {
                    inFlight++;
                    maxInFlight = Math.Max(maxInFlight, inFlight);
                }

                await Task.Delay(40, ct);

                lock (gate)
                {
                    inFlight--;
                }

                return "summary";
            });

        IOptionsMonitor<ManifestChunkSummarizationOptions> options =
            new MockOptionsMonitor<ManifestChunkSummarizationOptions>(
                new ManifestChunkSummarizationOptions
                {
                    Enabled = true,
                    SafeTokenLimit = 50,
                    MaxConcurrentSummaries = 4,
                });

        ManifestChunkSummarizer sut = new(summaryClient.Object, options);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("a", score: 0.10, text: heavyText),
            CreateManifestHit("b", score: 0.20, text: heavyText),
            CreateManifestHit("c", score: 0.30, text: heavyText),
            CreateManifestHit("d", score: 0.40, text: heavyText),
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        result.Should().HaveCount(4);
        result.Should().OnlyContain(hit => hit.Text!.StartsWith("[Summarized manifest chunk]", StringComparison.Ordinal));
        summaryClient.Verify(
            c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Exactly(4));
        maxInFlight.Should().BeGreaterThan(1);
    }

    [Fact]
    public async Task MaybeSummarizeAsync_returns_within_safe_token_limit_when_summary_client_is_verbose()
    {
        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        summaryClient
            .Setup(c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string source, CancellationToken _) => new string('s', source.Length));

        ManifestChunkSummarizer sut = CreateSummarizer(summaryClient.Object, safeTokenLimit: 150);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("high", score: 0.95, text: heavyText),
            CreateManifestHit("low", score: 0.10, text: heavyText),
        ];

        IReadOnlyList<RetrievalHit> result = await sut.MaybeSummarizeAsync(hits, CancellationToken.None);

        ManifestChunkSummarizer.EstimateTotalTokens(result).Should().BeLessThanOrEqualTo(150);
    }

    [Fact]
    public async Task MaybeSummarizeAsync_when_cancellation_requested_during_parallel_summaries_propagates()
    {
        using CancellationTokenSource cts = new();
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Mock<IManifestChunkSummaryCompletionClient> summaryClient = new();
        summaryClient
            .Setup(c => c.SummarizeChunkAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(async (string _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                return "summary";
            });

        IOptionsMonitor<ManifestChunkSummarizationOptions> options =
            new MockOptionsMonitor<ManifestChunkSummarizationOptions>(
                new ManifestChunkSummarizationOptions
                {
                    Enabled = true,
                    SafeTokenLimit = 50,
                    MaxConcurrentSummaries = 4,
                });

        ManifestChunkSummarizer sut = new(summaryClient.Object, options);

        string heavyText = new('x', 400);
        IReadOnlyList<RetrievalHit> hits =
        [
            CreateManifestHit("a", score: 0.10, text: heavyText),
            CreateManifestHit("b", score: 0.20, text: heavyText),
            CreateManifestHit("c", score: 0.30, text: heavyText),
        ];

        Task act = Task.Run(async () => await sut.MaybeSummarizeAsync(hits, cts.Token));

        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cts.CancelAsync();

        Func<Task> assert = async () => await act;
        await assert.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void SelectSummarizationPrefix_stops_once_overage_is_covered()
    {
        string heavyText = new('x', 400);
        List<RetrievalHit> candidates =
        [
            CreateManifestHit("low", score: 0.1, text: heavyText),
            CreateManifestHit("mid", score: 0.5, text: heavyText),
            CreateManifestHit("high", score: 0.9, text: heavyText),
        ];

        int estimated = ManifestChunkSummarizer.EstimateTotalTokens(candidates);
        int safeLimit = estimated - TokenAwareContextBudget.EstimateTokenCount(heavyText) + 1;

        IReadOnlyList<RetrievalHit> prefix =
            ManifestChunkSummarizer.SelectSummarizationPrefix(candidates, estimated, safeLimit);

        prefix.Should().ContainSingle().Which.ChunkId.Should().Be("low");
    }

    private static ManifestChunkSummarizer CreateSummarizer(
        IManifestChunkSummaryCompletionClient summaryClient,
        int safeTokenLimit)
    {
        IOptionsMonitor<ManifestChunkSummarizationOptions> options =
            new MockOptionsMonitor<ManifestChunkSummarizationOptions>(
                new ManifestChunkSummarizationOptions
                {
                    Enabled = true,
                    SafeTokenLimit = safeTokenLimit,
                    MaxConcurrentSummaries = 4,
                });

        return new ManifestChunkSummarizer(summaryClient, options);
    }

    private static RetrievalHit CreateManifestHit(string chunkId, double score, string text)
    {
        return new RetrievalHit
        {
            ChunkId = chunkId,
            DocumentId = "doc-1",
            CorpusKind = nameof(CorpusKind.PriorManifest),
            SourceType = "PriorManifestDecision",
            SourceId = chunkId,
            Title = chunkId,
            Text = text,
            Score = score,
        };
    }

    private sealed class MockOptionsMonitor<T>(T value) : IOptionsMonitor<T> where T : class
    {
        public T CurrentValue => value;

        public T Get(string? name) => value;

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
