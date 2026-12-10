using System.Text.Json.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class Fnd156StatefulAuthorizationWitnessState
{
    [JsonPropertyName("via")]
    public string? Via
    {
        get;
        set;
    }

    [JsonPropertyName("node")]
    public string Node
    {
        get;
        set;
    } = string.Empty;

    [JsonPropertyName("principal")]
    public string Principal
    {
        get;
        set;
    } = string.Empty;

    [JsonPropertyName("tick")]
    public int Tick
    {
        get;
        set;
    }

    [JsonPropertyName("permitUntil")]
    public int PermitUntil
    {
        get;
        set;
    }
}