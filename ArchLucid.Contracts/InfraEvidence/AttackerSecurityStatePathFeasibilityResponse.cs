using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AttackerSecurityStatePathFeasibilityResponse
{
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

    /// <summary>Use <see cref="AttackerSecurityStatePathFeasibilityStatusKind" /> values.</summary>
    [Required]
    public string Status
    {
        get;
        set;
    } = AttackerSecurityStatePathFeasibilityStatusKind.Unknown;

    [Required]
    public string ReasonCode
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Use <see cref="AttackerSecurityStatePathFeasibilityGateKind" /> values.</summary>
    [Required]
    public string Gate
    {
        get;
        set;
    } = AttackerSecurityStatePathFeasibilityGateKind.Withhold;

    private List<AttackerSecurityStatePathWitnessStep> witness = [];

    public List<AttackerSecurityStatePathWitnessStep> Witness
    {
        get => witness;
        set => witness = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>False — feasibility within the model does not authorize action or promotion.</summary>
    public bool AuthorizesExecution
    {
        get;
        set;
    }
}