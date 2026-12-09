using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AttackerSecurityStateTraceEvaluationResponse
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

    /// <summary>Rollup across ordered transitions; never authorizes execution.</summary>
    [Required]
    public string ChainOutcomeKind
    {
        get;
        set;
    } = AttackerSecurityStateTransitionOutcomeKind.Unverified;

    [Required]
    public string ChainReasonCode
    {
        get;
        set;
    } = string.Empty;

    private List<AttackerSecurityStateTransitionEvaluation> transitionEvaluations = [];

    public List<AttackerSecurityStateTransitionEvaluation> TransitionEvaluations
    {
        get => transitionEvaluations;
        set => transitionEvaluations = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>False — evaluation is model-only.</summary>
    public bool AuthorizesExecution
    {
        get;
        set;
    }
}