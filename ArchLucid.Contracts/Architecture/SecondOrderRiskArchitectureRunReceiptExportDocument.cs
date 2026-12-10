using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-147 offline export envelope for architecture-run second-order receipts (not synthetic worlds).</summary>
public sealed class SecondOrderRiskArchitectureRunReceiptExportDocument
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
    } = "fnd147-second-order-architecture-run-export";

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

    public string? RunId
    {
        get;
        set;
    }

    public bool SecondOrderBlocksRecommendation
    {
        get;
        set;
    }

    private List<string> secondOrderAdvisoryGaps = [];

    public List<string> SecondOrderAdvisoryGaps
    {
        get => secondOrderAdvisoryGaps;
        set => secondOrderAdvisoryGaps = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> evidenceGaps = [];

    public List<string> EvidenceGaps
    {
        get => evidenceGaps;
        set => evidenceGaps = ContractCollectionDefaults.Coalesce(value);
    }

    public SecondOrderOfflineHarnessParityReceipt OfflineHarnessParity
    {
        get;
        set;
    } = new();
}