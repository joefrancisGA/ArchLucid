using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioOptionAssessment
{
    public string OptionId
    {
        get;
        set;
    } = string.Empty;

    public string Layer
    {
        get;
        set;
    } = string.Empty;

    /// <summary>ReadyWithinModeledBounds, PrerequisiteFailed, PrerequisiteUnknown, Infeasible, InvalidSelection.</summary>
    public string Status
    {
        get;
        set;
    } = string.Empty;

    public long? ModeledCoveragePoints
    {
        get;
        set;
    }

    private List<SystemicRootCausePortfolioPrerequisiteAssessment> prerequisites = [];

    public List<SystemicRootCausePortfolioPrerequisiteAssessment> Prerequisites
    {
        get => prerequisites;
        set => prerequisites = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> issues = [];

    public List<string> Issues
    {
        get => issues;
        set => issues = ContractCollectionDefaults.Coalesce(value);
    }
}