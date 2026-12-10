using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;

namespace ArchLucid.Host.Composition.Composition;

internal sealed class AuthorityOmissionBootProofAuthorityRunOrchestrator : IAuthorityRunOrchestrator
{
    public Task<RunRecord> ExecuteAsync(
        ContextIngestionRequest request,
        CancellationToken cancellationToken = default,
        string? evidenceBundleIdForDeferredWork = null,
        IArchLucidUnitOfWork? enlistUnitOfWork = null)
    {
        throw CreateNotSupported();

    }

    public Task<RunRecord> CompleteQueuedAuthorityPipelineAsync(
        ContextIngestionRequest request,
        CancellationToken cancellationToken = default)
    {
        throw CreateNotSupported();
    }

    private static NotSupportedException CreateNotSupported()
    {
        return new NotSupportedException("Authority capability is omitted in the FND-196 boot proof host.");
    }
}