using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-150 architecture-run receipt binding options (FND-146–148 graph outputs).</summary>
public sealed class SecondOrderRiskAssuranceReceiptRequest
{
    private List<FailureDomainNodePair> failureDomainNodePairs = [];

    public List<FailureDomainNodePair> FailureDomainNodePairs
    {
        get => failureDomainNodePairs;
        set => failureDomainNodePairs = ContractCollectionDefaults.Coalesce(value);
    }

    public bool IncludeConcentrationPreview
    {
        get;
        set;
    } = true;

    /// <summary>When true, include auto N-1 contingencies from the recorded graph (FND-148).</summary>
    public bool IncludeRecordedConcentrationPreview
    {
        get;
        set;
    } = true;

    private List<SystemicRootCauseConcentrationContingency> concentrationContingencies = [];

    public List<SystemicRootCauseConcentrationContingency> ConcentrationContingencies
    {
        get => concentrationContingencies;
        set => concentrationContingencies = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Optional FND-148 graph-preview budgets (POST parity with infra routes).</summary>
    public OperationalDependencyConcentrationGraphPreviewOptions? ConcentrationGraphPreviewOptions
    {
        get;
        set;
    }
}