using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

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

    private List<string> timelineAdvisoryGaps = [];

    public List<string> TimelineAdvisoryGaps
    {
        get => timelineAdvisoryGaps;
        set => timelineAdvisoryGaps = ContractCollectionDefaults.Coalesce(value);
    }
}