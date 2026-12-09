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

    /// <summary>Layer advisory or material second-order risk requires human approval before execution.</summary>
    public bool RequiresHumanApproval
    {
        get;
        set;
    }

    /// <summary>Ready option only: FND-149 second-order gaps require explicit human approval.</summary>
    public bool RequiresHumanApprovalForSecondOrderRisk
    {
        get;
        set;
    }
}