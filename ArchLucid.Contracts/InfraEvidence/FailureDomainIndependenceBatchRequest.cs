using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-146 multi-pair POST body (inventory snapshot and sealed run routes).</summary>
public sealed class FailureDomainIndependenceBatchRequest
{
    private List<FailureDomainNodePair> nodePairs = [];

    public List<FailureDomainNodePair> NodePairs
    {
        get => nodePairs;
        set => nodePairs = ContractCollectionDefaults.Coalesce(value);
    }

    public string? RequiredClasses
    {
        get;
        set;
    }
}