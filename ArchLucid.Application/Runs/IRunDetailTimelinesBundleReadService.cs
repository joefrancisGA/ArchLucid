using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Runs;

/// <summary>Loads pipeline audit and stage outcome timelines for the run-detail timelines bundle.</summary>
public interface IRunDetailTimelinesBundleReadService
{
    /// <summary>
    ///     Returns <see langword="null" /> when the run does not exist or the pipeline timeline is unavailable.
    /// </summary>
    Task<RunDetailTimelinesBundleReadModel?> TryBuildAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default);
}