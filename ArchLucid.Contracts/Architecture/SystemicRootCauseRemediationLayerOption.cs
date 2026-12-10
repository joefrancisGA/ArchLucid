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

    private List<string> linkedPortfolioCauseKeys = [];

    public List<string> LinkedPortfolioCauseKeys
    {
        get => linkedPortfolioCauseKeys;
        set => linkedPortfolioCauseKeys = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> linkedPortfolioActionKeys = [];

    public List<string> LinkedPortfolioActionKeys
    {
        get => linkedPortfolioActionKeys;
        set => linkedPortfolioActionKeys = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> portfolioEvidenceSha256 = [];

    public List<string> PortfolioEvidenceSha256
    {
        get => portfolioEvidenceSha256;
        set => portfolioEvidenceSha256 = ContractCollectionDefaults.Coalesce(value);
    }
}