namespace ArchLucid.Core.Llm;

/// <summary>Vendor-neutral embedding generation seam; production registers an Azure OpenAI adapter from host composition.</summary>
public interface IEmbeddingGenerationClient
{
    Task<float[]> EmbedAsync(string text, CancellationToken ct);

    Task<IReadOnlyList<float[]>> EmbedManyAsync(IReadOnlyList<string> texts, CancellationToken ct);
}