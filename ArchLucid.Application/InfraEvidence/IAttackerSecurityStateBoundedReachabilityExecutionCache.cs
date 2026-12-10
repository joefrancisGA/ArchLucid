using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — cross-request reuse of bounded reachability executions (TB-2411-adjacent).</summary>
public interface IAttackerSecurityStateBoundedReachabilityExecutionCache
{
    bool TryGet(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        out AttackerSecurityStateBoundedReachabilityResponse? response);

    void Remember(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        AttackerSecurityStateBoundedReachabilityResponse response);
}