using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AttackerSecurityStateTransition
{
    [Required]
    public string TransitionId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string FromNodeId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string ToNodeId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string PrincipalId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string NextPrincipalId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string ScopeKey
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Use <see cref="AttackerSecurityStateEvidenceKind" /> values.</summary>
    [Required]
    public string EvidenceKind
    {
        get;
        set;
    } = AttackerSecurityStateEvidenceKind.Missing;

    /// <summary>Use <see cref="AttackerSecurityStateConditionKind" /> values.</summary>
    [Required]
    public string ConditionKind
    {
        get;
        set;
    } = AttackerSecurityStateConditionKind.Unknown;

    public int ValidFromTick
    {
        get;
        set;
    }

    public int ValidToTick
    {
        get;
        set;
    }

    public bool RequiresPermit
    {
        get;
        set;
    }

    public int GrantUntilTick
    {
        get;
        set;
    }

    /// <summary>Maps hop confidence to per-hop structural confidence (not whole-path feasibility).</summary>
    [Required]
    public string IndividualHopConfidence
    {
        get;
        set;
    } = string.Empty;

    public string EvidenceReference
    {
        get;
        set;
    } = string.Empty;

    private List<string> projectionGaps = [];

    public List<string> ProjectionGaps
    {
        get => projectionGaps;
        set => projectionGaps = value ?? [];
    }
}