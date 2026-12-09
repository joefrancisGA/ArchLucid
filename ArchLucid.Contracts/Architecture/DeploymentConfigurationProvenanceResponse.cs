using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Read model for FND-141 deployment provenance pinned on a run's context snapshot.</summary>
public sealed class DeploymentConfigurationProvenanceResponse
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

    private List<DeploymentConfigurationProvenanceGraph> graphs = [];

    public List<DeploymentConfigurationProvenanceGraph> Graphs
    {
        get => graphs;
        set => graphs = ContractCollectionDefaults.Coalesce(value);
    }
}