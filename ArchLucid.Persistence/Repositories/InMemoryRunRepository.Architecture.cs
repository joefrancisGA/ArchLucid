using System.Data.SqlTypes;

using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;

namespace ArchLucid.Persistence.Repositories;

public sealed partial class InMemoryRunRepository
{
    /// <inheritdoc />
    public Task<IReadOnlyList<RunRecord>> ListByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(scope);

        if (architectureId == Guid.Empty)
            return Task.FromResult<IReadOnlyList<RunRecord>>([]);

        List<RunRecord> runs = _store.Values
            .Where(run =>
                RunRepositoryCore.IsActiveInScope(run, scope)
                && run.ArchitectureId == architectureId)
            .OrderByDescending(run => run.CreatedUtc)
            .ThenByDescending(run => new SqlGuid(run.RunId))
            .Select(RunRepositoryCore.ForArchitectureListProjection)
            .ToList();

        return Task.FromResult<IReadOnlyList<RunRecord>>(runs);
    }

    /// <inheritdoc />
    public Task<int> CountByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(scope);

        if (architectureId == Guid.Empty)
            return Task.FromResult(0);

        int count = _store.Values.Count(run =>
            RunRepositoryCore.IsActiveInScope(run, scope)
            && run.ArchitectureId == architectureId);

        return Task.FromResult(count);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<RunRecord>> ListWithNullArchitectureIdAsync(
        ScopeContext scope,
        int take,
        (DateTime CreatedUtc, Guid RunId)? after,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(scope);

        if (take <= 0)
            return Task.FromResult<IReadOnlyList<RunRecord>>([]);

        List<RunRecord> runs = _store.Values
            .Where(run =>
                RunRepositoryCore.IsActiveInScope(run, scope)
                && !run.ArchitectureId.HasValue)
            .Where(run => after is not { } cursor
                || run.CreatedUtc > cursor.CreatedUtc
                || (run.CreatedUtc == cursor.CreatedUtc
                    && new SqlGuid(run.RunId).CompareTo(new SqlGuid(cursor.RunId)) > 0))
            .OrderBy(run => run.CreatedUtc)
            .ThenBy(run => new SqlGuid(run.RunId))
            .Take(take)
            .Select(RunRepositoryCore.ForNullArchitectureBackfillListProjection)
            .ToList();

        return Task.FromResult<IReadOnlyList<RunRecord>>(runs);
    }
}
