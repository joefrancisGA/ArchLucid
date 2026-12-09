using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCauseRemediationLayerOption
{
    [Required]
    public string OptionId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Use <see cref="RemediationCausalLayerKind" /> values.</summary>
    [Required]
    public string Layer
    {
        get;
        set;
    } = string.Empty;

    public string? CandidateId
    {
        get;
        set;
    }

    public string? SharedModuleReferenceId
    {
        get;
        set;
    }

    private List<string> affectedFindingIds = [];

    public List<string> AffectedFindingIds
    {
        get => affectedFindingIds;
        set => affectedFindingIds = ContractCollectionDefaults.Coalesce(value);
    }

    public long ModeledCoveragePoints
    {
        get;
        set;
    }

    public bool RequiresHumanApproval
    {
        get;
        set;
    }

    private List<string> advisoryGaps = [];

    public List<string> AdvisoryGaps
    {
        get => advisoryGaps;
        set => advisoryGaps = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>FND-143 slice 2: portfolio cause keys when a reviewed proposal is bound.</summary>
    private List<string> portfolioLinkedCauseKeys = [];

    public List<string> PortfolioLinkedCauseKeys
    {
        get => portfolioLinkedCauseKeys;
        set => portfolioLinkedCauseKeys = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> portfolioEvidenceSha256Pins = [];

    public List<string> PortfolioEvidenceSha256Pins
    {
        get => portfolioEvidenceSha256Pins;
        set => portfolioEvidenceSha256Pins = ContractCollectionDefaults.Coalesce(value);
    }
}