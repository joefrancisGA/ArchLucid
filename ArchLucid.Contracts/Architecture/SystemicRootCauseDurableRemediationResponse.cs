using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCauseDurableRemediationResponse
{
    public Guid? ContextSnapshotId
    {
        get;
        set;
    }

    private List<SystemicDurableRemediationInstanceProgress> instances = [];

    public List<SystemicDurableRemediationInstanceProgress> Instances
    {
        get => instances;
        set => instances = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AllInstancesVerified
    {
        get;
        set;
    }

    /// <summary>False — FND-144 milestones are evidentiary only.</summary>
    public bool AuthorizesExecution
    {
        get;
        set;
    }
}