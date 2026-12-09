using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Core.Persistence.ApplicationPorts.Context;

/// <summary>
///     Applies advisory Terraform mapping rows to FND-141 deployment provenance graphs pinned on a context snapshot.
/// </summary>
public interface IDeploymentProvenanceAdvisoryEnricher
{
    Task EnrichAsync(
        ContextSnapshot snapshot,
        ContextIngestionRequest request,
        RunRecord run,
        ScopeContext scope,
        CancellationToken cancellationToken = default);
}