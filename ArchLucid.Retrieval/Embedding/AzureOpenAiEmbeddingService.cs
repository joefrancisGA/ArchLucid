using System.Diagnostics.CodeAnalysis;

using ArchLucid.Core.Llm;

namespace ArchLucid.Retrieval.Embedding;

/// <summary>
///     <see cref="IEmbeddingService" /> adapter over <see cref="IEmbeddingGenerationClient" /> for DI composition.
/// </summary>
[ExcludeFromCodeCoverage(Justification =
    "Passthrough adapter; all logic lives in the embedding generation port which is tested via its interface.")]
public sealed class AzureOpenAiEmbeddingService(IEmbeddingGenerationClient client) : IEmbeddingService
{
    /// <inheritdoc />
    public Task<float[]> EmbedAsync(string text, CancellationToken ct)
    {
        return client.EmbedAsync(text, ct);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<float[]>> EmbedManyAsync(IReadOnlyList<string> texts, CancellationToken ct)
    {
        return client.EmbedManyAsync(texts, ct);
    }
}
