using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Draft portfolio cause/action rows for custodian review (FND-143 slice 2).</summary>
public sealed class SystemicRootCausePortfolioProposalBinding
{
    public Guid? InventorySnapshotId
    {
        get;
        set;
    }

    private List<SystemicRootCausePortfolioCauseDraft> causes = [];

    public List<SystemicRootCausePortfolioCauseDraft> Causes
    {
        get => causes;
        set => causes = ContractCollectionDefaults.Coalesce(value);
    }

    private List<SystemicRootCausePortfolioActionDraft> actions = [];

    public List<SystemicRootCausePortfolioActionDraft> Actions
    {
        get => actions;
        set => actions = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> bindingGaps = [];

    public List<string> BindingGaps
    {
        get => bindingGaps;
        set => bindingGaps = ContractCollectionDefaults.Coalesce(value);
    }

    public SystemicRemediationReviewedCaptureAttachment? ReviewedCaptureAttachment
    {
        get;
        set;
    }
}