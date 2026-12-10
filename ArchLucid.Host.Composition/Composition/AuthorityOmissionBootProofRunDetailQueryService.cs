using ArchLucid.Application;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Host.Composition.Composition;

/// <summary>FND-196: satisfies <see cref="IRunDetailQueryService" /> for DI validation when authority is omitted.</summary>
internal sealed class AuthorityOmissionBootProofRunDetailQueryService : IRunDetailQueryService
{
    public Task<ArchitectureRunDetail?> GetRunDetailAsync(string runId, CancellationToken cancellationToken = default)
    {
        _ = runId;
        _ = cancellationToken;

        return Task.FromResult<ArchitectureRunDetail?>(null);
    }

    public Task<ArchitectureRunDetail?> GetRunDetailForOperatorEnrichAsync(
        string runId,
        CancellationToken cancellationToken = default)
    {
        _ = runId;
        _ = cancellationToken;

        return Task.FromResult<ArchitectureRunDetail?>(null);
    }

    public Task<ArchitectureRunDetail?> GetRunDetailForRollupAsync(string runId, CancellationToken cancellationToken = default)
    {
        _ = runId;
        _ = cancellationToken;

        return Task.FromResult<ArchitectureRunDetail?>(null);
    }

    public Task<ArchitectureRunDetail?> GetRunDetailForRoiAsync(string runId, CancellationToken cancellationToken = default)
    {
        _ = runId;
        _ = cancellationToken;

        return Task.FromResult<ArchitectureRunDetail?>(null);
    }

    public Task<IReadOnlyList<RunSummary>> ListRunSummariesAsync(CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;

        return Task.FromResult<IReadOnlyList<RunSummary>>(Array.Empty<RunSummary>());
    }

    public Task<(IReadOnlyList<RunSummary> Items, bool HasMore, string? NextCursor)> ListRunSummariesKeysetAsync(
        string? cursor,
        int take,
        CancellationToken cancellationToken = default)
    {
        _ = cursor;
        _ = take;
        _ = cancellationToken;

        return Task.FromResult<(IReadOnlyList<RunSummary>, bool, string?)>((Array.Empty<RunSummary>(), false, null));
    }

    public Task<(IReadOnlyList<RunSummary> Items, bool HasMore)> ListRunSummariesOffsetAsync(
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        _ = offset;
        _ = limit;
        _ = cancellationToken;

        return Task.FromResult<(IReadOnlyList<RunSummary>, bool)>((Array.Empty<RunSummary>(), false));
    }
}