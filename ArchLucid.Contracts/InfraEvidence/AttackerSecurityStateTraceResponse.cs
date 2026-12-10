using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AttackerSecurityStateTraceResponse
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

    public AttackerSecurityStateSnapshot? InitialState
    {
        get;
        set;
    }

    private List<AttackerSecurityStateTransition> transitions = [];

    public List<AttackerSecurityStateTransition> Transitions
    {
        get => transitions;
        set => transitions = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> traceGaps = [];

    public List<string> TraceGaps
    {
        get => traceGaps;
        set => traceGaps = ContractCollectionDefaults.Coalesce(value);
    }

    private List<AttackerSecurityStateTransition> alternateTransitions = [];

    /// <summary>
    /// FND-154 branching-search edges not on the stored witness path (reachability only; feasibility uses
    /// <see cref="Transitions"/>).
    /// </summary>
    public List<AttackerSecurityStateTransition> AlternateTransitions
    {
        get => alternateTransitions;
        set => alternateTransitions = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>False — FND-151 trace is evidentiary only.</summary>
    public bool AuthorizesExecution
    {
        get;
        set;
    }
}