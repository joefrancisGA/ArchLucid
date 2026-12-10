using System.Text.Json.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-156 ArchLucid product pipeline receipt over FND-151–155 (does not authorize promotion).</summary>
public sealed class Fnd156StatefulAuthorizationPipelineReceipt
{
    public const string ScopeValue = "fnd156-synthetic-authorization";

    public int SchemaVersion
    {
        get;
        set;
    } = 1;

    public string Scope
    {
        get;
        set;
    } = ScopeValue;

    public string SuiteSha256
    {
        get;
        set;
    } = string.Empty;

    public string ReleaseSha
    {
        get;
        set;
    } = string.Empty;

    public string Product
    {
        get;
        set;
    } = "ArchLucid";

    public string Mode
    {
        get;
        set;
    } = "full";

    private List<Fnd156StatefulAuthorizationWorldReceipt> worlds = [];

    public List<Fnd156StatefulAuthorizationWorldReceipt> Worlds
    {
        get => worlds;
        set => worlds = value ?? [];
    }

    [JsonIgnore]
    public bool PromotionAuthorized
    {
        get;
        set;
    }
}