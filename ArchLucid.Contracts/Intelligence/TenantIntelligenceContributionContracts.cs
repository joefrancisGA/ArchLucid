using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.Intelligence;

public sealed class TenantIntelligenceContributionEnvelope
{
    [Required]
    public string TenantId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string ContributionEpoch
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string Purpose
    {
        get;
        set;
    } = string.Empty;

    public bool TrainingPurposeOptIn
    {
        get;
        set;
    }

    [Required]
    public string SchemaVersion
    {
        get;
        set;
    } = "1";

    [Required]
    public string CoarseSignalType
    {
        get;
        set;
    } = string.Empty;
}

public sealed class TenantIntelligenceContributionAdmissionVerdict
{
    public bool Admitted
    {
        get;
        set;
    }

    private List<string> blockingReasons = [];

    public List<string> BlockingReasons
    {
        get => blockingReasons;
        set => blockingReasons = value ?? [];
    }
}