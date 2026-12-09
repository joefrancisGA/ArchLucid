using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class DurableRemediationTargetReceipt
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
}