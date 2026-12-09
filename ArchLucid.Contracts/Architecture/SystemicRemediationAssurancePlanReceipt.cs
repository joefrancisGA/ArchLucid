using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRemediationAssurancePlanReceipt
{
    private List<string> selectedLayerOptionIds = [];

    public List<string> SelectedLayerOptionIds
    {
        get => selectedLayerOptionIds;
        set => selectedLayerOptionIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> coveredFindingIds = [];

    public List<string> CoveredFindingIds
    {
        get => coveredFindingIds;
        set => coveredFindingIds = ContractCollectionDefaults.Coalesce(value);
    }

    public long Benefit
    {
        get;
        set;
    }
}