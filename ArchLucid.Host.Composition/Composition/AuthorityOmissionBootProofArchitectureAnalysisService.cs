using ArchLucid.Application.Analysis;

namespace ArchLucid.Host.Composition.Composition;

internal sealed class AuthorityOmissionBootProofArchitectureAnalysisService : IArchitectureAnalysisService
{
    public Task<ArchitectureAnalysisReport> BuildAsync(
        ArchitectureAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        _ = request;
        _ = cancellationToken;

        throw new NotSupportedException("Authority capability is omitted in the FND-196 boot proof host.");
    }
}