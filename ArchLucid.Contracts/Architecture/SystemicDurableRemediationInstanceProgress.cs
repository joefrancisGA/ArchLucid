using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicDurableRemediationInstanceProgress
{
    [Required]
    public string ObservedRuntimeNodeId
    {
        get;
        set;
    } = string.Empty;

    public string? CloudResourceArmId
    {
        get;
        set;
    }

    /// <summary>Use <see cref="SystemicDurableRemediationMilestoneStatus" /> values.</summary>
    [Required]
    public string MilestoneStatus
    {
        get;
        set;
    } = SystemicDurableRemediationMilestoneStatus.Unknown;

    private List<string> milestoneGaps = [];

    public List<string> MilestoneGaps
    {
        get => milestoneGaps;
        set => milestoneGaps = value ?? [];
    }
}