using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioCompareRequest
{
    private List<SystemicRootCausePortfolioOptionActionBinding> optionActionBindings = [];

    /// <summary>Maps advisory <c>layerOptionId</c> to reviewed portfolio graph action ids.</summary>
    public List<SystemicRootCausePortfolioOptionActionBinding> OptionActionBindings
    {
        get => optionActionBindings;
        set => optionActionBindings = ContractCollectionDefaults.Coalesce(value);
    }

    public SystemicRootCausePortfolioPrerequisiteReceipt? PrerequisiteReceipt
    {
        get;
        set;
    }

    public SystemicRemediationReviewedCaptureAttachment? ReviewedCaptureAttachment
    {
        get;
        set;
    }
}