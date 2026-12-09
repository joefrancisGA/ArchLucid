using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class DurableRemediationVerificationRequest
{
    public string? SourceRevision
    {
        get;
        set;
    }

    public Guid? SourceEvidenceId
    {
        get;
        set;
    }

    private List<DurableRemediationTargetReceipt> targets = [];

    public List<DurableRemediationTargetReceipt> Targets
    {
        get => targets;
        set => targets = ContractCollectionDefaults.Coalesce(value);
    }

    private List<DurableRemediationDeploymentReceipt> deployments = [];

    public List<DurableRemediationDeploymentReceipt> Deployments
    {
        get => deployments;
        set => deployments = ContractCollectionDefaults.Coalesce(value);
    }

    private List<DurableRemediationObservationReceipt> observations = [];

    public List<DurableRemediationObservationReceipt> Observations
    {
        get => observations;
        set => observations = ContractCollectionDefaults.Coalesce(value);
    }
}