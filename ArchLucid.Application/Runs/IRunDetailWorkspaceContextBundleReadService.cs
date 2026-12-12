using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Runs;

/// <summary>Application read service for the run-detail workspace-context page bundle.</summary>
public interface IRunDetailWorkspaceContextBundleReadService
{
    Task<RunDetailWorkspaceContextBundleReadModel?> BuildAsync(
        ScopeContext scope,
        Guid runId,
        IRunDetailPageBundleShareAccess shareAccess,
        CancellationToken cancellationToken = default);
}