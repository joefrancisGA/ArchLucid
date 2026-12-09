using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Evidence anchor for portfolio proposal drafts (FND-143). Not a reviewed digest by itself.</summary>
public sealed class PortfolioProposalEvidenceRef
{
    public string Kind
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string RecordId
    {
        get;
        set;
    } = string.Empty;
}