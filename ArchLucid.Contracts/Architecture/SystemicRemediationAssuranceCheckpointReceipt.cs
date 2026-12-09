using System.Text.Json.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRemediationAssuranceCheckpointReceipt
{
    [JsonPropertyName("at")]
    public int At
    {
        get;
        set;
    }

    [JsonPropertyName("instances")]
    public Dictionary<string, SystemicRemediationAssuranceInstanceCheckpointReceipt> Instances
    {
        get;
        set;
    } = new(StringComparer.Ordinal);
}