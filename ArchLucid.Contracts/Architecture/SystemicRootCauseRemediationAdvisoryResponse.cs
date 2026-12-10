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

    /// <summary>Present when a reviewed portfolio proposal was bound to layer options (FND-143 slice 2).</summary>
    public string? ReviewedPortfolioProposalSha256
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