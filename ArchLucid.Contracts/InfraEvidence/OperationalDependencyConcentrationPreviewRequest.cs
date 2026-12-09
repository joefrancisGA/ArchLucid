using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-148 explicit-scenario concentration preview (advisory only).</summary>
public sealed class OperationalDependencyConcentrationPreviewRequest
{
    public bool TopologyComplete
    {
        get;
        set;
    }

    private List<OperationalDependencyConcentrationPreviewNode> nodes = [];

    public List<OperationalDependencyConcentrationPreviewNode> Nodes
    {
        get => nodes;
        set => nodes = ContractCollectionDefaults.Coalesce(value);
    }

    private List<OperationalDependencyConcentrationPreviewContingency> contingencies = [];

    public List<OperationalDependencyConcentrationPreviewContingency> Contingencies
    {
        get => contingencies;
        set => contingencies = ContractCollectionDefaults.Coalesce(value);
    }
}