using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class DurableRemediationInstanceMilestone
{
    [Required]
    public Guid InstanceId
    {
        get;
        set;
    }

    [Required]
    public Guid ResourceId
    {
        get;
        set;
    }

    /// <summary>Use <see cref="DurableRemediationMilestoneStatus" /> values.</summary>
    [Required]
    public string MilestoneStatus
    {
        get;
        set;
    } = DurableRemediationMilestoneStatus.Unknown;
}