using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-142 read model for a run's deterministic shared-cause candidates.</summary>
public sealed class SystemicRootCauseCandidateResponse
{
    public Guid ContextSnapshotId
    {
        get;
        set;
    }

    public Guid? AdvisoryTerraformInventorySnapshotId
    {
        get;
        set;
    }

    public Guid? FindingsSnapshotId
    {
        get;
        set;
    }

    public Guid? GraphSnapshotId
    {
        get;
        set;
    }

    private List<SystemicRootCauseCandidate> candidates = [];

    public List<SystemicRootCauseCandidate> Candidates
    {
        get => candidates;
        set => candidates = ContractCollectionDefaults.Coalesce(value);
    }
}