using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Scoped cache facade: process memory plus optional analysis-recovery read-through.</summary>
public sealed class AttackerSecurityStateBoundedReachabilityExecutionCache : IAttackerSecurityStateBoundedReachabilityExecutionCache
{
    private readonly AttackerSecurityStateBoundedReachabilityExecutionMemoryCache _processMemory;
    private readonly AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReader? _recoveryReader;

    public AttackerSecurityStateBoundedReachabilityExecutionCache(
        AttackerSecurityStateBoundedReachabilityExecutionMemoryCache processMemory,
        AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReader? recoveryReader = null)
    {
        _processMemory = processMemory;
        _recoveryReader = recoveryReader;
    }

    public bool TryGet(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        out AttackerSecurityStateBoundedReachabilityResponse? response)
    {
        if (_processMemory.TryGet(scope, snapshotId, pathId, executionDigest, out response))
        {
            return true;
        }

        if (_recoveryReader is not null
            && _recoveryReader.TryRead(scope, snapshotId, pathId, executionDigest, out response)
            && response is not null)
        {
            _processMemory.Remember(scope, snapshotId, pathId, executionDigest, response);

            return true;
        }

        response = null;

        return false;
    }

    public void Remember(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        AttackerSecurityStateBoundedReachabilityResponse response)
    {
        _processMemory.Remember(scope, snapshotId, pathId, executionDigest, response);
    }
}