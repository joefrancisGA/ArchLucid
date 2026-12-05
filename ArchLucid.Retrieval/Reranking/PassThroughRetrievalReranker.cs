using ArchLucid.Core.Retrieval;

namespace ArchLucid.Retrieval.Reranking;

/// <summary>Returns candidates in existing score order when reranking is disabled.</summary>
public sealed class PassThroughRetrievalReranker : IRetrievalReranker
{
    /// <inheritdoc />
    public Task<IReadOnlyList<RetrievalHit>> RerankAsync(
        string queryText,
        IReadOnlyList<RetrievalHit> candidates,
        int finalTopK,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryText);
        ArgumentNullException.ThrowIfNull(candidates);
        cancellationToken.ThrowIfCancellationRequested();

        if (candidates.Count == 0 || finalTopK <= 0)
            return Task.FromResult<IReadOnlyList<RetrievalHit>>([]);

        int take = Math.Min(finalTopK, candidates.Count);

        IReadOnlyList<RetrievalHit> result = candidates
            .OrderByDescending(static hit => hit.Score)
            .Take(take)
            .ToList();

        return Task.FromResult(result);
    }
}
