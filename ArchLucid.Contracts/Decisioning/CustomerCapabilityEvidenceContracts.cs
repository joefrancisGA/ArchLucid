using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Decisioning;

public static class CustomerEvidenceSupportKind
{
    public const string Supported = "supported";
    public const string Unsupported = "unsupported";
    public const string Conditional = "conditional";
    public const string Stale = "stale";
    public const string Unknown = "unknown";
}

public sealed class CustomerCapabilityObservation
{
    [Required]
    public string ServiceSku
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string Region
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string Support
    {
        get;
        set;
    } = CustomerEvidenceSupportKind.Unknown;

    [Required]
    public string ObservedAtUtc
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string EvidenceId
    {
        get;
        set;
    } = string.Empty;
}

public sealed class CustomerEntitlementObservation
{
    [Required]
    public string SubscriptionId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string Feature
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string Support
    {
        get;
        set;
    } = CustomerEvidenceSupportKind.Unknown;

    [Required]
    public string EvidenceId
    {
        get;
        set;
    } = string.Empty;
}

public sealed class RemediationPrerequisitePredicate
{
    [Required]
    public string PredicateId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string RequiredSupport
    {
        get;
        set;
    } = CustomerEvidenceSupportKind.Supported;
}

public sealed class RemediationFeasibilityVerdictDto
{
    [Required]
    public string Verdict
    {
        get;
        set;
    } = "inconclusive";

    private List<string> blockingReasons = [];

    public List<string> BlockingReasons
    {
        get => blockingReasons;
        set => blockingReasons = ContractCollectionDefaults.Coalesce(value);
    }
}