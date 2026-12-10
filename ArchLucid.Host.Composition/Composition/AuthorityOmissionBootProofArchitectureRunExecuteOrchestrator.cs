using ArchLucid.Application;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration;

namespace ArchLucid.Host.Composition.Composition;

internal sealed class AuthorityOmissionBootProofArchitectureRunExecuteOrchestrator : IArchitectureRunExecuteOrchestrator
{
    public Task<ExecuteRunResult> ExecuteRunAsync(string runId, CancellationToken cancellationToken = default)
    {
        _ = runId;
        _ = cancellationToken;

        throw CreateNotSupported();
    }

    public Task<ExecuteRunResult> ExecuteSelectiveRunAsync(
        string runId,
        SelectiveAgentExecuteRequest request,
        CancellationToken cancellationToken = default)
    {
        _ = runId;
        _ = request;
        _ = cancellationToken;

        throw CreateNotSupported();
    }

    private static NotSupportedException CreateNotSupported()
    {
        return new NotSupportedException("Authority capability is omitted in the FND-196 boot proof host.");
    }
}