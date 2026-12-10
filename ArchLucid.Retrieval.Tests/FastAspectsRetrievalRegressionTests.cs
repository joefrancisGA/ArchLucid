using System.Security.Cryptography;
using System.Text;

using ArchLucid.Core.Manifest;
using ArchLucid.Core.Retrieval;
using ArchLucid.Core.Scoping;
using ArchLucid.Retrieval.Chunking;
using ArchLucid.Retrieval.Embedding;
using ArchLucid.Retrieval.FineTuning;
using ArchLucid.Retrieval.FineTuning.Evaluation;
using ArchLucid.Retrieval.FineTuning.Export;
using ArchLucid.Retrieval.FineTuning.Models;
using ArchLucid.Retrieval.FineTuning.Orchestration;
using ArchLucid.Retrieval.FineTuning.Registry;
using ArchLucid.Retrieval.Indexing;
using ArchLucid.Retrieval.Models;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Retrieval.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class FastAspectsRetrievalRegressionTests
{
    [Theory]
    [InlineData("Control (Network): ")]
    [InlineData("A long header that will consume the entire 36-character chunk budget: ")]
    public void Policy_chunks_with_long_unpunctuated_text_respect_the_limit_and_keep_the_tail(string header)
    {
        const string tail = "END42";
        string document = header + new string('a', 120) + tail;
        IReadOnlyList<string> chunks = new PolicyPackChunker().Chunk(document, maxChars: 36, overlap: 6);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.InRange(chunk.Length, 1, 36));
        Assert.EndsWith(tail, chunks[^1], StringComparison.Ordinal);
        if (header.Length < 36)
            Assert.All(chunks, chunk => Assert.StartsWith(header, chunk, StringComparison.Ordinal));
    }

    [Fact]
    public void Unicode_chunk_shape_change_invalidates_all_affected_strategy_fingerprints()
    {
        static string Hash(string label) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(label)));
        Assert.NotEqual(Hash("PolicyPackChunker:900:120"), ChunkingStrategyFingerprint.Compute(CorpusKind.PolicyPack));
        Assert.NotEqual(Hash("PolicyPackChunker:900:120:v2"), ChunkingStrategyFingerprint.Compute(CorpusKind.PolicyPack));
        Assert.NotEqual(Hash("PriorManifestChunker:800:100"), ChunkingStrategyFingerprint.Compute(CorpusKind.PriorManifest));
        Assert.NotEqual(Hash("SimpleTextChunker:1200:150"), ChunkingStrategyFingerprint.Compute(CorpusKind.Conversation));
        Assert.NotEqual(Hash("StructureAwareTextChunker:1200:150"),
            ChunkingStrategyFingerprint.Compute(CorpusKind.Conversation, ArchLucid.Core.Configuration.RetrievalChunkingStrategy.Semantic));
    }

    [Fact]
    public void Budget_truncation_counts_the_note_and_keeps_well_formed_utf16()
    {
        string tiny = TokenAwareContextBudget.TruncateToTokenBudget("abcdefgh", out bool truncated, 2, 1);
        Assert.True(truncated);
        Assert.InRange(tiny.Length, 1, 2);

        string unicode = TokenAwareContextBudget.TruncateToTokenBudget("a😀z😀", out truncated, 3, 1);
        Assert.True(truncated);
        Assert.InRange(unicode.Length, 1, 3);
        _ = new UTF8Encoding(false, true).GetBytes(unicode);

        string normal = TokenAwareContextBudget.TruncateToTokenBudget(new string('x', 300), out truncated, 150, 1);
        Assert.True(truncated);
        Assert.InRange(normal.Length, 1, 150);
        Assert.Contains("[Context truncated:", normal, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cached_embeddings_are_not_mutable_through_a_single_result_or_batch_hit()
    {
        using MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 16 });
        Mock<IEmbeddingService> inner = new();
        float[] providerVector = [1f, 2f];
        float[] batchVector = [3f, 4f];
        inner.Setup(x => x.EmbedAsync("single", CancellationToken.None)).ReturnsAsync(providerVector);
        inner.Setup(x => x.EmbedManyAsync(It.IsAny<IReadOnlyList<string>>(), CancellationToken.None))
            .ReturnsAsync([batchVector]);
        CachingEmbeddingService service = new(inner.Object, cache, Monitor(new EmbeddingContentHashCacheOptions()),
            Mock.Of<IEmbeddingModelIdentity>(x => x.ModelId == "synthetic" && x.ExpectedDimension == 2));

        float[] original = await service.EmbedAsync("single", CancellationToken.None);
        original[0] = 99;
        IReadOnlyList<float[]> mixed = await service.EmbedManyAsync(["single", "batch"], CancellationToken.None);
        Assert.Equal(1f, mixed[0][0]);
        mixed[0][0] = 98;
        mixed[1][0] = 97;
        IReadOnlyList<float[]> hits = await service.EmbedManyAsync(["single", "batch", "batch"], CancellationToken.None);
        Assert.Equal(1f, hits[0][0]);
        Assert.Equal(3f, hits[1][0]);
        hits[1][0] = 96;
        Assert.Equal(3f, hits[2][0]);
        Assert.Equal(3f, (await service.EmbedAsync("batch", CancellationToken.None))[0]);
        inner.Verify(x => x.EmbedManyAsync(It.IsAny<IReadOnlyList<string>>(), CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData(double.NaN, 0.9, 0.7)]
    [InlineData(0.6, double.NaN, 0.7)]
    [InlineData(0.6, double.PositiveInfinity, 0.7)]
    [InlineData(0.6, 1.1, 0.7)]
    [InlineData(0.6, 0.9, double.NaN)]
    public void Invalid_scores_or_a_bad_floor_do_not_promote(double previous, double next, double floor)
    {
        GoldenCohortFineTuningPromotionGate gate = new(Monitor(new FineTuningOptions { MinEvalSupportRatio = floor }));
        Assert.False(gate.Evaluate(previous, next).Promoted);
    }

    [Fact]
    public async Task Rejected_candidate_leaves_the_incumbent_active()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Mock<IAcceptedManifestTrainingDataExporter> exporter = new();
        exporter.Setup(x => x.ExportAsync(scope, It.IsAny<IReadOnlyList<ManifestDocument>>(), CancellationToken.None))
            .ReturnsAsync(new FineTuningTrainingExportResult
            {
                Records = [new FineTuningTrainingRecord { SystemPrompt = "Synthetic", UserPrompt = "Input", AssistantCompletion = "Output" }],
            });
        FineTunedModelRegistryEntry rejected = new() { TenantId = scope.TenantId, Status = FineTuningJobStatus.Pending };
        Mock<IFineTuningJobOrchestrator> job = new();
        job.SetupGet(x => x.IsConfigured).Returns(true);
        job.Setup(x => x.SubmitJobAsync(scope.TenantId, It.IsAny<IReadOnlyList<FineTuningTrainingRecord>>(),
                string.Empty, CancellationToken.None))
            .ReturnsAsync(rejected);
        InMemoryFineTunedModelRegistry registry = new();
        FineTunedModelRegistryEntry incumbent = new()
        {
            TenantId = scope.TenantId, Status = FineTuningJobStatus.Succeeded, IsActive = true,
        };
        await registry.SaveAsync(incumbent, CancellationToken.None);
        GoldenCohortFineTuningPromotionGate gate = new(Monitor(new FineTuningOptions()));
        OnlineFineTuningOrchestrationService service = new(exporter.Object, job.Object, gate, registry);

        var result = await service.RunPipelineAsync(scope, [], 0.9, 0.7, CancellationToken.None);

        Assert.False(result.Eval!.Promoted);
        Assert.Equal(FineTuningJobStatus.Failed, result.Job!.Status);
        Assert.False(result.Job.IsActive);
        Assert.Same(incumbent, await registry.TryGetActiveAsync(scope.TenantId, CancellationToken.None));
        Assert.Null(incumbent.RolledBackUtc);
    }

    [Fact]
    public async Task Platform_doc_hash_tracks_equal_length_edits_with_the_same_file_timestamp()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"archlucid-doc-hash-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            string file = Path.Combine(directory, "0001-example.md");
            DateTime stamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            PlatformDocCorpusIndexer indexer = new(Monitor(new PlatformDocCorpusIndexerOptions
            {
                DocsRootDirectory = directory, AllowListedLibraryRelativePaths = [],
            }));
            File.WriteAllText(file, "ordinary text A");
            File.SetLastWriteTimeUtc(file, stamp);
            RetrievalDocument before = Assert.Single(await indexer.BuildDocumentsAsync(CancellationToken.None));
            File.WriteAllText(file, "ordinary text B");
            File.SetLastWriteTimeUtc(file, stamp);
            RetrievalDocument after = Assert.Single(await indexer.BuildDocumentsAsync(CancellationToken.None));

            Assert.Equal(before.DocumentId, after.DocumentId);
            Assert.Equal(before.CreatedUtc, after.CreatedUtc);
            Assert.NotEqual(before.ContentHash, after.ContentHash);

            File.SetLastWriteTimeUtc(file, stamp.AddDays(1));
            RetrievalDocument unchanged = Assert.Single(await indexer.BuildDocumentsAsync(CancellationToken.None));
            Assert.Equal(after.ContentHash, unchanged.ContentHash);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static IOptionsMonitor<T> Monitor<T>(T options) where T : class =>
        Mock.Of<IOptionsMonitor<T>>(m => m.CurrentValue == options);
}
