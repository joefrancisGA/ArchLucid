using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.InfraEvidence;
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

    private List<FailureDomainNodePair> failureDomainNodePairs = [];

    public List<FailureDomainNodePair> FailureDomainNodePairs
    {
        get => failureDomainNodePairs;
        set => failureDomainNodePairs = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>When true, evaluate N-1 concentration contingencies projected from the sealed run dependency graph (FND-148).</summary>
    public bool IncludeRecordedConcentrationPreview
    {
        get;
        set;
    }

    private List<SystemicRootCauseConcentrationContingency> concentrationContingencies = [];

    /// <summary>Explicit contingency loss sets (merged with recorded graph contingencies when both are present).</summary>
    public List<SystemicRootCauseConcentrationContingency> ConcentrationContingencies
    {
        get => concentrationContingencies;
        set => concentrationContingencies = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Optional FND-148 graph-preview budgets (parity with second-order receipt POST).</summary>
    public OperationalDependencyConcentrationGraphPreviewOptions? ConcentrationGraphPreviewOptions
    {
        get;
        set;
    }
}