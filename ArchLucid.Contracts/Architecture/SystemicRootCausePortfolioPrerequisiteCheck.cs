using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioPrerequisiteCheck
{
    [Required]
    public string PortfolioActionId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Region, Sku, Quota, or Policy.</summary>
    [Required]
    public string Requirement
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Met, NotMet, or Unknown.</summary>
    [Required]
    public string State
    {
        get;
        set;
    } = "Unknown";

    public string? EvidenceId
    {
        get;
        set;
    }
}