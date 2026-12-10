using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioCompareResponse
{
    private List<SystemicRootCausePortfolioOptionAssessment> options = [];

    public List<SystemicRootCausePortfolioOptionAssessment> Options
    {
        get => options;
        set => options = ContractCollectionDefaults.Coalesce(value);
    }

    public string? BestReadyOptionId
    {
        get;
        set;
    }

    public string? VerifiedSharedModulePreferenceOptionId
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

    public bool AuthorizesExecution
    {
        get;
        set;
    }

    /// <summary>True when material second-order shared-failure-domain gaps block recommending a ready option.</summary>
    public bool SecondOrderBlocksRecommendation
    {
        get;
        set;
    }

    private List<string> lowerConcentrationReadyOptionIds = [];

    /// <summary>Ready resource/guardrail options to review when <see cref="SecondOrderBlocksRecommendation"/> is true.</summary>
    public List<string> LowerConcentrationReadyOptionIds
    {
        get => lowerConcentrationReadyOptionIds;
        set => lowerConcentrationReadyOptionIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<SystemicRootCausePortfolioConcentrationContingencyDelta> secondOrderConcentrationContingencyDeltas = [];

    /// <summary>FND-148 definite contingency rows that informed lower-concentration surfacing.</summary>
    public List<SystemicRootCausePortfolioConcentrationContingencyDelta> SecondOrderConcentrationContingencyDeltas
    {
        get => secondOrderConcentrationContingencyDeltas;
        set => secondOrderConcentrationContingencyDeltas = ContractCollectionDefaults.Coalesce(value);
    }

    private List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> perOptionConcentrationContingencySimulations = [];

    /// <summary>When layer options bind different cloud resources, contingency rows matched per option (FND-149 slice 8).</summary>
    public List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> PerOptionConcentrationContingencySimulations
    {
        get => perOptionConcentrationContingencySimulations;
        set => perOptionConcentrationContingencySimulations = ContractCollectionDefaults.Coalesce(value);
    }

    private List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> perOptionConcentrationGraphPreviews = [];

    /// <summary>When layer options bind different cloud resources, scoped FND-148 concentration previews per option (FND-149 slice 9).</summary>
    public List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> PerOptionConcentrationGraphPreviews
    {
        get => perOptionConcentrationGraphPreviews;
        set => perOptionConcentrationGraphPreviews = ContractCollectionDefaults.Coalesce(value);
    }
}