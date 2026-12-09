using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public static class DurableRemediationMilestoneKind
{
    public const string Unknown = "unknown";
    public const string SourceCorrected = "source-corrected";
    public const string Deployed = "deployed";
    public const string Verified = "verified";
}

public sealed class DurableRemediationInstanceTarget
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

public sealed class DurableRemediationSourceReceiptDto
{
    [Required]
    public string SourceRevision
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public Guid EvidenceId
    {
        get;
        set;
    }
}

public sealed class DurableRemediationDeploymentReceiptDto
{
    [Required]
    public DurableRemediationInstanceTarget Target
    {
        get;
        set;
    } = new();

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

public sealed class DurableRemediationObservationReceiptDto
{
    [Required]
    public DurableRemediationInstanceTarget Target
    {
        get;
        set;
    } = new();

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

public sealed class DurableRemediationCoverageEvaluateRequest
{
    private List<DurableRemediationInstanceTarget> affectedInstances = [];

    public List<DurableRemediationInstanceTarget> AffectedInstances
    {
        get => affectedInstances;
        set => affectedInstances = ContractCollectionDefaults.Coalesce(value);
    }

    public DurableRemediationSourceReceiptDto? SourceCorrection
    {
        get;
        set;
    }

    private List<DurableRemediationDeploymentReceiptDto> deployments = [];

    public List<DurableRemediationDeploymentReceiptDto> Deployments
    {
        get => deployments;
        set => deployments = ContractCollectionDefaults.Coalesce(value);
    }

    private List<DurableRemediationObservationReceiptDto> observations = [];

    public List<DurableRemediationObservationReceiptDto> Observations
    {
        get => observations;
        set => observations = ContractCollectionDefaults.Coalesce(value);
    }
}

public sealed class DurableRemediationInstanceProgressDto
{
    [Required]
    public DurableRemediationInstanceTarget Target
    {
        get;
        set;
    } = new();

    [Required]
    public string Stage
    {
        get;
        set;
    } = DurableRemediationMilestoneKind.Unknown;
}

public sealed class DurableRemediationCoverageResponse
{
    private List<DurableRemediationInstanceProgressDto> instances = [];

    public List<DurableRemediationInstanceProgressDto> Instances
    {
        get => instances;
        set => instances = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AllVerified
    {
        get;
        set;
    }
}