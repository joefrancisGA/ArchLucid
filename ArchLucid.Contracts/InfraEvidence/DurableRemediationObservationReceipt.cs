using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class DurableRemediationObservationReceipt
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

    [Required]
    public Guid DeploymentId
    {
        get;
        set;
    }

    public DateTimeOffset ObservedUtc
    {
        get;
        set;
    }

    public DateTimeOffset ExpiresUtc
    {
        get;
        set;
    }

    [Required]
    public Guid EvidenceId
    {
        get;
        set;
    }

    public bool ControlEffective
    {
        get;
        set;
    }
}