using ArchLucid.Core.Llm;

namespace ArchLucid.Retrieval.Embedding;

/// <summary>
///     Azure OpenAI–named embedding adapter surface; extends the vendor-neutral <see cref="IEmbeddingGenerationClient" />.
/// </summary>
public interface IOpenAiEmbeddingClient : IEmbeddingGenerationClient
{
}
