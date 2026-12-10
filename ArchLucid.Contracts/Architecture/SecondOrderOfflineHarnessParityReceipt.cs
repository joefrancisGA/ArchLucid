using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Maps architecture-run tokens onto FND-150 offline harness claim vocabulary (advisory only).</summary>
public sealed class SecondOrderOfflineHarnessParityReceipt
{
    public string SyntheticScope
    {
        get;
        set;
    } = "fnd150-synthetic-second-order-risk";

    public string MappedPredictionGate
    {
        get;
        set;
    } = "hold";

    private List<string> deltaIntroduced = [];

    public List<string> DeltaIntroduced
    {
        get => deltaIntroduced;
        set => deltaIntroduced = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> deltaRemoved = [];

    public List<string> DeltaRemoved
    {
        get => deltaRemoved;
        set => deltaRemoved = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> deltaUnresolved = [];

    public List<string> DeltaUnresolved
    {
        get => deltaUnresolved;
        set => deltaUnresolved = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> deltaRetained = [];

    public List<string> DeltaRetained
    {
        get => deltaRetained;
        set => deltaRetained = ContractCollectionDefaults.Coalesce(value);
    }
}