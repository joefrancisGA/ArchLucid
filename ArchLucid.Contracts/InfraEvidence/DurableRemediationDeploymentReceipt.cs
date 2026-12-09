using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class DurableRemediationDeploymentReceipt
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
    public string SourceRevision
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public Guid DeploymentId
    {
        get;
        set;
    }

    public DateTimeOffset DeployedUtc
    {
        get;
        set;
    }
}