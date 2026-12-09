using ArchLucid.Persistence.Coordination.Retrieval;

namespace ArchLucid.Host.Composition.Composition;

/// <summary>FND-196 boot proof: satisfies DI when authority outbox workers are absent.</summary>
internal sealed class AuthorityOmissionBootProofRetrievalIndexingOutboxProcessor : IRetrievalIndexingOutboxProcessor
{
    public Task<int> ProcessPendingBatchAsync(CancellationToken ct)
    {
        _ = ct;

        return Task.FromResult(0);
    }
}