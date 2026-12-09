using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioCauseDraft
{
    [Required]
    public string ProposalKey
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string SystemicCandidateId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Use <see cref="SystemicRootCauseAttributionStatus" /> values from the linked candidate.</summary>
    [Required]
    public string AttributionStatus
    {
        get;
        set;
    } = SystemicRootCauseAttributionStatus.Candidate;

    private List<string> operationalFindingIds = [];

    /// <summary>Resolved SecureNow finding ids when inventory bindings exist.</summary>
    public List<string> OperationalFindingIds
    {
        get => operationalFindingIds;
        set => operationalFindingIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> architectureFindingIds = [];

    public List<string> ArchitectureFindingIds
    {
        get => architectureFindingIds;
        set => architectureFindingIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<PortfolioProposalEvidenceRef> evidence = [];

    public List<PortfolioProposalEvidenceRef> Evidence
    {
        get => evidence;
        set => evidence = ContractCollectionDefaults.Coalesce(value);
    }
}