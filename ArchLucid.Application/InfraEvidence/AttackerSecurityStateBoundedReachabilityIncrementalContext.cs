using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — carries the last bounded reachability execution for incremental reuse.</summary>
public sealed class AttackerSecurityStateBoundedReachabilityIncrementalContext
{
    private readonly IAttackerSecurityStateBoundedReachabilityExecutionCache? _executionCache;

    public AttackerSecurityStateBoundedReachabilityIncrementalContext(
        IAttackerSecurityStateBoundedReachabilityExecutionCache? executionCache = null)
    {
        _executionCache = executionCache;
    }

    public string? LastExecutionDigest
    {
        get;
        set;
    }

    public AttackerSecurityStateBoundedReachabilityResponse? LastResponse
    {
        get;
        set;
    }

    public bool TryRestoreFromCache(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        out AttackerSecurityStateBoundedReachabilityResponse? response)
    {
        if (_executionCache is null)
        {
            response = null;

            return false;
        }

        return _executionCache.TryGet(scope, snapshotId, pathId, executionDigest, out response);
    }

    public void RememberExecution(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        AttackerSecurityStateBoundedReachabilityResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(executionDigest);

        LastExecutionDigest = executionDigest;
        LastResponse = AttackerSecurityStateBoundedReachabilitySearcher.CloneForIncrementalStorage(response);

        if (_executionCache is not null)
        {
            _executionCache.Remember(scope, snapshotId, pathId, executionDigest, response);
        }
    }
}