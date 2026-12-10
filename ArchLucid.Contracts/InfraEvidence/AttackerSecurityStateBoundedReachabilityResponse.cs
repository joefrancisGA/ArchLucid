using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AttackerSecurityStateBoundedReachabilityResponse
{
    public const int DefaultMaxExpansions = 64;

    public const int MaximumMaxExpansions = 256;

    public int ContractVersion
    {
        get;
        set;
    } = AttackerSecurityStateContractVersion.Current;

    public Guid PathId
    {
        get;
        set;
    }

    public Guid SnapshotId
    {
        get;
        set;
    }

    public string? GoalNodeId
    {
        get;
        set;
    }

    public int MaxExpansions
    {
        get;
        set;
    } = DefaultMaxExpansions;

    public bool SearchComplete
    {
        get;
        set;
    }

    public int ExpandedStateCount
    {
        get;
        set;
    }

    public int ReusedStateCount
    {
        get;
        set;
    }

    /// <summary>True when incremental context skipped replay because inputs matched the prior execution.</summary>
    public bool PriorExecutionReused
    {
        get;
        set;
    }

    /// <summary>When search is incomplete, typically `budget` (not proof of infeasibility).</summary>
    public string? IncompleteReasonCode
    {
        get;
        set;
    }

    public AttackerSecurityStatePathFeasibilityResponse? PathFeasibility
    {
        get;
        set;
    }

    [Required]
    public bool AuthorizesExecution
    {
        get;
        set;
    }
}