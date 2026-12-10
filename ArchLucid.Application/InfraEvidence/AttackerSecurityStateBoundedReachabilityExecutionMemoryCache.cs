using System.Collections.Concurrent;

using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Process-wide bounded reachability execution slots with tenant-scoped keys.</summary>
public sealed class AttackerSecurityStateBoundedReachabilityExecutionMemoryCache
    : IAttackerSecurityStateBoundedReachabilityExecutionCache
{
    private const int MaximumEntries = 512;

    private readonly ConcurrentDictionary<CacheKey, AttackerSecurityStateBoundedReachabilityResponse> _entries = new();

    public bool TryGet(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        out AttackerSecurityStateBoundedReachabilityResponse? response)
    {
        ArgumentNullException.ThrowIfNull(executionDigest);

        if (!_entries.TryGetValue(new CacheKey(scope, snapshotId, pathId, executionDigest), out AttackerSecurityStateBoundedReachabilityResponse? stored)
            || stored is null)
        {
            response = null;

            return false;
        }

        response = AttackerSecurityStateBoundedReachabilitySearcher.CloneForIncrementalStorage(stored);

        return true;
    }

    public void Remember(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        AttackerSecurityStateBoundedReachabilityResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(executionDigest);

        if (_entries.Count >= MaximumEntries)
        {
            TrimEntries();
        }

        CacheKey key = new(scope, snapshotId, pathId, executionDigest);
        _entries[key] = AttackerSecurityStateBoundedReachabilitySearcher.CloneForIncrementalStorage(response);
    }

    private void TrimEntries()
    {
        foreach (CacheKey key in _entries.Keys.Take(_entries.Count / 2).ToList())
        {
            _entries.TryRemove(key, out _);
        }
    }

    private readonly record struct CacheKey(
        ProjectScopeKey Scope,
        Guid SnapshotId,
        Guid PathId,
        string ExecutionDigest);
}