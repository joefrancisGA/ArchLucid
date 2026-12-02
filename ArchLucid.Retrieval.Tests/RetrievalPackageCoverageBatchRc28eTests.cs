using ArchLucid.Core.Retrieval;
using ArchLucid.Retrieval.Reranking;

using FluentAssertions;

namespace ArchLucid.Retrieval.Tests;

/// <summary>
///     RC28e package-coverage batch: lexical overlap and pass-through retrieval rerankers.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RetrievalPackageCoverageBatchRc28eTests
{
    [Fact]
    public async Task LexicalOverlapRetrievalReranker_RerankAsync_returns_empty_for_no_candidates()
    {
        LexicalOverlapRetrievalReranker reranker = new();

        IReadOnlyList<RetrievalHit> result = await reranker.RerankAsync("private endpoint", [], 3, CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task LexicalOverlapRetrievalReranker_RerankAsync_prefers_token_overlap_and_policy_pack_boost()
    {
        List<RetrievalHit> candidates =
        [
            new()
            {
                ChunkId = "low",
                DocumentId = "doc-low",
                SourceType = "Manifest",
                SourceId = "low",
                Title = "Unrelated topic",
                Text = "generic platform guidance",
                Score = 0.99,
            },
            new()
            {
                ChunkId = "high",
                DocumentId = "doc-high",
                SourceType = "PolicyPack",
                SourceId = "pp-1",
                CorpusKind = nameof(CorpusKind.PolicyPack),
                Title = "Private endpoint requirement",
                Text = "Require private endpoint access for data plane.",
                Score = 0.1,
            },
        ];

        LexicalOverlapRetrievalReranker reranker = new();

        IReadOnlyList<RetrievalHit> result = await reranker.RerankAsync(
            "private endpoint data plane",
            candidates,
            finalTopK: 1,
            CancellationToken.None);

        result.Should().ContainSingle();
        result[0].ChunkId.Should().Be("high");
    }

    [Fact]
    public async Task LexicalOverlapRetrievalReranker_RerankAsync_does_not_apply_policy_pack_boost_without_lexical_overlap()
    {
        List<RetrievalHit> candidates =
        [
            new()
            {
                ChunkId = "manifest",
                DocumentId = "doc-manifest",
                SourceType = "Manifest",
                SourceId = "manifest",
                Title = "Unrelated topic",
                Text = "generic platform guidance",
                Score = 0.99,
            },
            new()
            {
                ChunkId = "policy",
                DocumentId = "doc-policy",
                SourceType = "PolicyPack",
                SourceId = "pp-1",
                CorpusKind = nameof(CorpusKind.PolicyPack),
                Title = "Different controls",
                Text = "unrelated compliance wording",
                Score = 0.1,
            },
        ];

        LexicalOverlapRetrievalReranker reranker = new();

        IReadOnlyList<RetrievalHit> result = await reranker.RerankAsync(
            "zztop",
            candidates,
            finalTopK: 1,
            CancellationToken.None);

        result.Should().ContainSingle();
        result[0].ChunkId.Should().Be("manifest");
    }

    [Fact]
    public async Task LexicalOverlapRetrievalReranker_RerankAsync_breaks_zero_overlap_ties_by_vector_score()
    {
        List<RetrievalHit> candidates =
        [
            new()
            {
                ChunkId = "low",
                DocumentId = "doc-low",
                SourceType = "Manifest",
                SourceId = "low",
                Title = "Unrelated",
                Text = "generic wording",
                Score = 0.2,
            },
            new()
            {
                ChunkId = "high",
                DocumentId = "doc-high",
                SourceType = "Manifest",
                SourceId = "high",
                Title = "Also unrelated",
                Text = "other generic wording",
                Score = 0.9,
            },
        ];

        LexicalOverlapRetrievalReranker reranker = new();

        IReadOnlyList<RetrievalHit> result = await reranker.RerankAsync(
            "zztop",
            candidates,
            finalTopK: 2,
            CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].ChunkId.Should().Be("high");
        result[1].ChunkId.Should().Be("low");
    }

    [Fact]
    public async Task LexicalOverlapRetrievalReranker_RerankAsync_does_not_apply_policy_pack_boost_for_single_character_tokens()
    {
        List<RetrievalHit> candidates =
        [
            new()
            {
                ChunkId = "manifest",
                DocumentId = "doc-manifest",
                CorpusKind = nameof(CorpusKind.TenantManifest),
                SourceType = "Manifest",
                SourceId = "manifest",
                Title = "Network segmentation",
                Text = "segmentation controls for subnets",
                Score = 0.95,
            },
            new()
            {
                ChunkId = "pack",
                DocumentId = "doc-pack",
                CorpusKind = nameof(CorpusKind.PolicyPack),
                SourceType = "PolicyPack",
                SourceId = "pack",
                Title = "x",
                Text = "x",
                Score = 0.10,
            },
        ];

        LexicalOverlapRetrievalReranker reranker = new();

        IReadOnlyList<RetrievalHit> result = await reranker.RerankAsync(
            "x",
            candidates,
            finalTopK: 2,
            CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].ChunkId.Should().Be("manifest");
    }

    [Fact]
    public async Task LexicalOverlapRetrievalReranker_RerankAsync_throws_for_blank_query()
    {
        LexicalOverlapRetrievalReranker reranker = new();
        List<RetrievalHit> candidates =
        [
            new()
            {
                ChunkId = "a",
                DocumentId = "doc",
                SourceType = "Manifest",
                SourceId = "a",
                Title = "A",
                Text = "alpha",
                Score = 1,
            },
        ];

        Func<Task> act = async () => await reranker.RerankAsync("  ", candidates, 1, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task PassThroughRetrievalReranker_RerankAsync_returns_empty_for_no_candidates()
    {
        PassThroughRetrievalReranker reranker = new();

        IReadOnlyList<RetrievalHit> result = await reranker.RerankAsync("query", [], 5, CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    public async Task Local_rerankers_return_no_hits_for_zero_limit(bool lexical, int finalTopK)
    {
        IRetrievalReranker reranker = lexical
            ? new LexicalOverlapRetrievalReranker()
            : new PassThroughRetrievalReranker();
        RetrievalHit hit = new() { ChunkId = "a", Title = "A", Text = "alpha", Score = 0.5 };

        IReadOnlyList<RetrievalHit> result = await reranker.RerankAsync("alpha", [hit], finalTopK, CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task PassThroughRetrievalReranker_RerankAsync_keeps_score_order_and_clamps_top_k()
    {
        List<RetrievalHit> candidates =
        [
            new()
            {
                ChunkId = "a",
                DocumentId = "doc-a",
                SourceType = "Manifest",
                SourceId = "a",
                Title = "A",
                Text = "alpha",
                Score = 0.2,
            },
            new()
            {
                ChunkId = "b",
                DocumentId = "doc-b",
                SourceType = "Manifest",
                SourceId = "b",
                Title = "B",
                Text = "beta",
                Score = 0.9,
            },
            new()
            {
                ChunkId = "c",
                DocumentId = "doc-c",
                SourceType = "Manifest",
                SourceId = "c",
                Title = "C",
                Text = "gamma",
                Score = 0.5,
            },
        ];

        PassThroughRetrievalReranker reranker = new();

        IReadOnlyList<RetrievalHit> result = await reranker.RerankAsync("ignored", candidates, finalTopK: 2, CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].ChunkId.Should().Be("b");
        result[1].ChunkId.Should().Be("c");
    }

    [Fact]
    public async Task PassThroughRetrievalReranker_RerankAsync_throws_when_candidates_null()
    {
        PassThroughRetrievalReranker reranker = new();

        Func<Task> act = async () => await reranker.RerankAsync("query", null!, 1, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
