using System.Text.Json.Serialization;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRemediationAssuranceInstanceCheckpointReceipt
{
    [JsonPropertyName("state")]
    public string State
    {
        get;
        set;
    } = "open";

    private List<string> milestones = [];

    [JsonPropertyName("milestones")]
    public List<string> Milestones
    {
        get => milestones;
        set => milestones = ContractCollectionDefaults.Coalesce(value);
    }
}