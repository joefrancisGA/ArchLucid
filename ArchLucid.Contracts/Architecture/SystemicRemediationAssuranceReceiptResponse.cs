using System.Text.Json.Serialization;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-145 product-side receipt projection (checkpoints remain incomplete until FND-144 persistence).</summary>
public sealed class SystemicRemediationAssuranceReceiptResponse
{
    public int SchemaVersion
    {
        get;
        set;
    } = 1;

    public string Scope
    {
        get;
        set;
    } = "fnd145-architecture-run-projection";

    public string Product
    {
        get;
        set;
    } = "ArchLucid";

    public string? RunId
    {
        get;
        set;
    }

    private Dictionary<string, string> attributionByInstanceKey = new(StringComparer.Ordinal);

    public Dictionary<string, string> AttributionByInstanceKey
    {
        get => attributionByInstanceKey;
        set => attributionByInstanceKey = value is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(value, StringComparer.Ordinal);
    }

    public SystemicRemediationAssurancePlanReceipt? Plan
    {
        get;
        set;
    }

    private List<string> evidenceGaps = [];

    public List<string> EvidenceGaps
    {
        get => evidenceGaps;
        set => evidenceGaps = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AuthorizesExecution
    {
        get;
        set;
    }

    private List<SystemicRemediationAssuranceWorldReceipt> worlds = [];

    [JsonPropertyName("worlds")]
    public List<SystemicRemediationAssuranceWorldReceipt> Worlds
    {
        get => worlds;
        set => worlds = ContractCollectionDefaults.Coalesce(value);
    }
}