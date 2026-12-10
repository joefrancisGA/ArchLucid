using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-149 offline export envelope for per-option portfolio compare concentration artifacts.</summary>
public sealed class SystemicRootCausePortfolioCompareOfflineExportDocument
{
    public int SchemaVersion
    {
        get;
        set;
    } = 1;

    public string Scope
    {
        get;
        set;
    } = "fnd149-portfolio-compare-per-option-export";

    public string ReleaseSha
    {
        get;
        set;
    } = string.Empty;

    public string RunId
    {
        get;
        set;
    } = string.Empty;

    public bool SecondOrderBlocksRecommendation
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

    private List<string> secondOrderAdvisoryGaps = [];

    public List<string> SecondOrderAdvisoryGaps
    {
        get => secondOrderAdvisoryGaps;
        set => secondOrderAdvisoryGaps = ContractCollectionDefaults.Coalesce(value);
    }

    private List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> perOptionConcentrationContingencySimulations = [];

    public List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> PerOptionConcentrationContingencySimulations
    {
        get => perOptionConcentrationContingencySimulations;
        set => perOptionConcentrationContingencySimulations = ContractCollectionDefaults.Coalesce(value);
    }

    private List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> perOptionConcentrationGraphPreviews = [];

    public List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> PerOptionConcentrationGraphPreviews
    {
        get => perOptionConcentrationGraphPreviews;
        set => perOptionConcentrationGraphPreviews = ContractCollectionDefaults.Coalesce(value);
    }
}