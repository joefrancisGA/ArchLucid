using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class DurableRemediationVerificationResponse
{
    private List<DurableRemediationInstanceMilestone> instances = [];

    public List<DurableRemediationInstanceMilestone> Instances
    {
        get => instances;
        set => instances = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AllInstancesVerified
    {
        get;
        set;
    }

    /// <summary>False — milestone evaluation is not execution authorization.</summary>
    public bool AuthorizesExecution
    {
        get;
        set;
    }
}