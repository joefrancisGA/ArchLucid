using ArchLucid.Application;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Contracts.Requests;

namespace ArchLucid.Host.Composition.Composition;

internal sealed class AuthorityOmissionBootProofArchitectureRunCreateOrchestrator : IArchitectureRunCreateOrchestrator
{
    public Task<CreateRunResult> CreateRunAsync(
        ArchitectureRequest request,
        CreateRunIdempotencyState? idempotency = null,
        CancellationToken cancellationToken = default)
    {
        throw CreateNotSupported();
    }

    public Task CompleteAsyncAcceptedCreateRunAsync(
        Guid runId,
        ArchitectureRequest request,
        CreateRunIdempotencyState? idempotency,
        CancellationToken cancellationToken = default,
        string? actorOverride = null)
    {
        throw CreateNotSupported();
    }

    private static NotSupportedException CreateNotSupported()
    {
        return new NotSupportedException("Authority capability is omitted in the FND-196 boot proof host.");
    }
}