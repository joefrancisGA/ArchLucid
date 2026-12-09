using System.Text.Json.Serialization;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRemediationAssuranceHarnessPlanReceipt
{
    private List<string> selected = [];

    [JsonPropertyName("selected")]
    public List<string> Selected
    {
        get => selected;
        set => selected = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> coveredInstances = [];

    [JsonPropertyName("coveredInstances")]
    public List<string> CoveredInstances
    {
        get => coveredInstances;
        set => coveredInstances = ContractCollectionDefaults.Coalesce(value);
    }

    [JsonPropertyName("benefit")]
    public long Benefit
    {
        get;
        set;
    }
}