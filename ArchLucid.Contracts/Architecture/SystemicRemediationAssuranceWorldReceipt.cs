using System.Text.Json.Serialization;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Harness-aligned world row for <c>evaluate_systemic_remediation.py</c> compare (checkpoints may be empty).</summary>
public sealed class SystemicRemediationAssuranceWorldReceipt
{
    [JsonPropertyName("worldId")]
    public string WorldId
    {
        get;
        set;
    } = "architecture-run";

    [JsonPropertyName("attribution")]
    public Dictionary<string, string> Attribution
    {
        get;
        set;
    } = new(StringComparer.Ordinal);

    [JsonPropertyName("plan")]
    public SystemicRemediationAssuranceHarnessPlanReceipt? Plan
    {
        get;
        set;
    }

    private List<SystemicRemediationAssuranceCheckpointReceipt> checkpoints = [];

    [JsonPropertyName("checkpoints")]
    public List<SystemicRemediationAssuranceCheckpointReceipt> Checkpoints
    {
        get => checkpoints;
        set => checkpoints = ContractCollectionDefaults.Coalesce(value);
    }
}