using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-150 architecture-run candidate receipt binding FND-146–148 graph-backed outputs (not synthetic worlds).</summary>
public sealed class SecondOrderRiskAssuranceReceiptResponse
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
    } = "fnd150-architecture-run-projection";

    public string Product
    {
        get;
        set;
    } = "ArchLucid";

    public string? RunId
    {
        get;
        set;
    }

    public Guid? OperationalDependencyGraphSnapshotId
    {
        get;
        set;
    }

    private List<SecondOrderRiskFailureDomainCandidateReceipt> failureDomainCandidates = [];

    public List<SecondOrderRiskFailureDomainCandidateReceipt> FailureDomainCandidates
    {
        get => failureDomainCandidates;
        set => failureDomainCandidates = ContractCollectionDefaults.Coalesce(value);
    }

    public OperationalDependencyConcentrationGraphPreviewResponse? ConcentrationGraphPreview
    {
        get;
        set;
    }

    private List<string> concentrationCompletenessGaps = [];

    public List<string> ConcentrationCompletenessGaps
    {
        get => concentrationCompletenessGaps;
        set => concentrationCompletenessGaps = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> secondOrderAdvisoryGaps = [];

    /// <summary>Portfolio-compare-aligned second-order gap tokens (FND-149).</summary>
    public List<string> SecondOrderAdvisoryGaps
    {
        get => secondOrderAdvisoryGaps;
        set => secondOrderAdvisoryGaps = ContractCollectionDefaults.Coalesce(value);
    }

    public bool SecondOrderBlocksRecommendation
    {
        get;
        set;
    }

    private List<string> evidenceGaps = [];

    public List<string> EvidenceGaps
    {
        get => evidenceGaps;
        set => evidenceGaps = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AuthorizesExecution
    {
        get;
        set;
    }
}