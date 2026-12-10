using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Persistence.InfraEvidence;

public sealed class OperationalSecurityFindingDetailResult
{
    public bool Succeeded
    {
        get;
        init;
    }

    public OperationalSecurityFindingRecord? Finding
    {
        get;
        init;
    }

    public IReadOnlyList<OperationalSecurityFindingMetadataRecord> Metadata
    {
        get;
        init;
    } = [];

    public IReadOnlyList<OperationalSecurityFindingObservationRecord> Observations
    {
        get;
        init;
    } = [];

    /// <summary>FND-155 — authority for the cited evidence path when hops exist (never authorizes execution).</summary>
    public AttackerSecurityStatePathAuthorityResponse? StateAwarePathAuthority
    {
        get;
        init;
    }

    public string? ErrorMessage
    {
        get;
        init;
    }
}