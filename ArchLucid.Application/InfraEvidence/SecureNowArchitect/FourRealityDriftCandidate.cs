using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed class FourRealityDriftCandidate
{
    public Guid SourcePathId
    {
        get;
        init;
    }

    public PathKind SourcePathKind
    {
        get;
        init;
    }

    public Guid CloudResourceId
    {
        get;
        init;
    }

    public string AzureResourceId
    {
        get;
        init;
    } = string.Empty;

    public string? ResourceType
    {
        get;
        init;
    }

    public Guid? RelatedChangeId
    {
        get;
        init;
    }

    public Guid? InventoryDiffId
    {
        get;
        init;
    }

    public FourRealityAccessPosture ObservedPosture
    {
        get;
        init;
    }

    public FourRealityAccessPosture TerraformPosture
    {
        get;
        init;
    }

    public FourRealityAccessPosture DiagramPosture
    {
        get;
        init;
    }

    public FourRealityAccessPosture HistoricalPosture
    {
        get;
        init;
    }

    public IReadOnlyList<SecurityEvidencePathHopRecord> SourceHops
    {
        get;
        init;
    } = [];
}
