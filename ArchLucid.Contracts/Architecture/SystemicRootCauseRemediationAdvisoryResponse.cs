using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCauseRemediationAdvisoryResponse
{
    public Guid? ContextSnapshotId
    {
        get;
        set;
    }

    public SystemicBenefitDedupSummary? BenefitDedup
    {
        get;
        set;
    }

    private List<SystemicRootCauseRemediationLayerOption> layerOptions = [];

    public List<SystemicRootCauseRemediationLayerOption> LayerOptions
    {
        get => layerOptions;
        set => layerOptions = ContractCollectionDefaults.Coalesce(value);
    }

    public string? RecommendedOptionId
    {
        get;
        set;
    }

    /// <summary>False — FND-143 remains advisory-only.</summary>
    public bool AuthorizesExecution
    {
        get;
        set;
    }

    public SystemicRootCausePortfolioProposalBinding? PortfolioProposalBinding
    {
        get;
        set;
    }

    private List<SystemicRootCausePortfolioOptionActionBinding> suggestedPortfolioCompareBindings = [];

    public List<SystemicRootCausePortfolioOptionActionBinding> SuggestedPortfolioCompareBindings
    {
        get => suggestedPortfolioCompareBindings;
        set => suggestedPortfolioCompareBindings = ContractCollectionDefaults.Coalesce(value);
    }

    public SystemicRemediationReviewedCaptureAttachment? ReviewedCaptureAttachment
    {
        get;
        set;
    }

  /// <summary>True when <see cref="ReviewedCaptureAttachment" /> came from a validated administrator spool sidecar.</summary>
    public bool ReviewedCaptureAttachmentFromSpool
    {
        get;
        set;
    }
}