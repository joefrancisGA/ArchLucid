using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Runs;

/// <summary>
///     Loads and assembles the critical run-detail page bundle (buyer summary, progress, manifest summary, artifacts).
///     Callers enforce HTTP share access and map <see cref="ConflictException" /> to problem details.
/// </summary>
public interface IRunDetailCriticalPageBundleReadService
{
    Task<RunDetailCriticalPageBundleReadModel?> TryBuildAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default);
}