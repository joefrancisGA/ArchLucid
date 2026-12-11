using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Runs;

/// <summary>Loads prior-vs-current run comparison for the workspace-context page bundle.</summary>
public interface IRunDetailWorkspacePriorCompareReadService
{
    Task<RunDetailWorkspacePriorCompareReadModel> LoadAsync(
        ScopeContext scope,
        Guid priorRunId,
        Guid currentRunId,
        CancellationToken cancellationToken = default);
}