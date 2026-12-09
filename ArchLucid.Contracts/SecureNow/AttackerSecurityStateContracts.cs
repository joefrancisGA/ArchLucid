using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.SecureNow;

public static class SecurityCapabilityLifetimeKind
{
    public const string Session = "session";
    public const string UntilRevoked = "until-revoked";
    public const string PointInTime = "point-in-time";
}

public sealed class AttackerSecurityStateSnapshot
{
    [Required]
    public string PrincipalId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string TenantScope
    {
        get;
        set;
    } = string.Empty;

    private List<string> effectiveCapabilities = [];

    public List<string> EffectiveCapabilities
    {
        get => effectiveCapabilities;
        set => effectiveCapabilities = ContractCollectionDefaults.Coalesce(value);
    }

    public string Lifetime
    {
        get;
        set;
    } = SecurityCapabilityLifetimeKind.PointInTime;

    public DateTimeOffset? ValidUntilUtc
    {
        get;
        set;
    }
}

public sealed class SecurityStateTransitionRequest
{
    [Required]
    public AttackerSecurityStateSnapshot FromState
    {
        get;
        set;
    } = new();

    [Required]
    public string TransitionKind
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string TargetResourceId
    {
        get;
        set;
    } = string.Empty;

    private List<string> requiredCapabilities = [];

    public List<string> RequiredCapabilities
    {
        get => requiredCapabilities;
        set => requiredCapabilities = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> evidenceReferenceIds = [];

    public List<string> EvidenceReferenceIds
    {
        get => evidenceReferenceIds;
        set => evidenceReferenceIds = ContractCollectionDefaults.Coalesce(value);
    }
}

public sealed class SecurityStateTransitionVerdict
{
    public bool Supported
    {
        get;
        set;
    }

    public string Classification
    {
        get;
        set;
    } = "unknown";

    private List<string> blockingReasons = [];

    public List<string> BlockingReasons
    {
        get => blockingReasons;
        set => blockingReasons = ContractCollectionDefaults.Coalesce(value);
    }
}