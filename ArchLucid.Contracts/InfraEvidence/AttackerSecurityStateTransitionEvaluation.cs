using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AttackerSecurityStateTransitionEvaluation
{
    [Required]
    public string TransitionId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Use <see cref="AttackerSecurityStateTransitionOutcomeKind" /> values.</summary>
    [Required]
    public string OutcomeKind
    {
        get;
        set;
    } = AttackerSecurityStateTransitionOutcomeKind.Unverified;

    [Required]
    public string ReasonCode
    {
        get;
        set;
    } = string.Empty;

    public AttackerSecurityStateSnapshot? StateBefore
    {
        get;
        set;
    }

    public AttackerSecurityStateSnapshot? StateAfter
    {
        get;
        set;
    }

    private List<string> evaluationGaps = [];

    public List<string> EvaluationGaps
    {
        get => evaluationGaps;
        set => evaluationGaps = ContractCollectionDefaults.Coalesce(value);
    }
}