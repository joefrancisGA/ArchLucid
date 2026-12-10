using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — carries the last bounded reachability execution for incremental reuse.</summary>
public sealed class AttackerSecurityStateBoundedReachabilityIncrementalContext
{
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
}