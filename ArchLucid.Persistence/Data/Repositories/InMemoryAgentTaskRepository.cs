using System.Data;

using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>
///     Thread-safe in-memory <see cref="IAgentTaskRepository" /> for tests.
/// </summary>
public sealed class InMemoryAgentTaskRepository : IAgentTaskRepository
{
    private readonly Lock _gate = new();
    private readonly List<AgentTask> _tasks = [];

    /// <inheritdoc />
    public Task CreateManyAsync(
        IEnumerable<AgentTask> tasks,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        cancellationToken.ThrowIfCancellationRequested();
        List<AgentTask> batch = tasks.Select(Clone).ToList();
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
            _tasks.AddRange(batch);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<AgentTask>> GetByRunIdAsync(
        ScopeContext scope,
        string runId,
        CancellationToken cancellationToken = default)
    {
        _ = scope;
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);

        lock (_gate)
        {
            Dictionary<string, AgentTask> merged = new(StringComparer.OrdinalIgnoreCase);

            foreach (string lookupKey in TechnologyLedgerRunIdLookup.EnumerateRunIdRepositoryLookupKeys(runId))
            {
                foreach (AgentTask task in _tasks
                             .Where(t => string.Equals(t.RunId, lookupKey, StringComparison.Ordinal))
                             .OrderBy(t => t.CreatedUtc))
                {
                    if (string.IsNullOrWhiteSpace(task.TaskId))
                        continue;

                    if (!merged.TryGetValue(task.TaskId, out AgentTask? existing)
                        || task.CreatedUtc > existing.CreatedUtc)
                    {
                        merged[task.TaskId] = task;
                    }
                }
            }

            List<AgentTask> list = merged.Values
                .OrderBy(t => t.CreatedUtc)
                .ThenBy(t => t.TaskId, StringComparer.OrdinalIgnoreCase)
                .Select(Clone)
                .ToList();

            return Task.FromResult<IReadOnlyList<AgentTask>>(list);
        }
    }

    private static AgentTask Clone(AgentTask task) => new()
    {
        TaskId = task.TaskId,
        RunId = task.RunId,
        AgentType = task.AgentType,
        AgentTypeKey = task.AgentTypeKey,
        Objective = task.Objective,
        Status = task.Status,
        CreatedUtc = task.CreatedUtc,
        CompletedUtc = task.CompletedUtc,
        EvidenceBundleRef = task.EvidenceBundleRef,
        AllowedTools = [.. (task.AllowedTools ?? [])],
        AllowedSources = [.. (task.AllowedSources ?? [])],
        ModelTierOverride = task.ModelTierOverride,
    };
}
