using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Runs;

/// <summary>Share decisions for deferred run-detail page-bundle reads (no HTTP/controller coupling).</summary>
public interface IRunDetailPageBundleShareAccess
{
    Task<bool> CanReadArchitectureAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default);

    Task<bool> CanReadRunAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default);
}