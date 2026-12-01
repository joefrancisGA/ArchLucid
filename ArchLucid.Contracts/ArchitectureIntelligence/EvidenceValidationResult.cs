using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.ArchitectureIntelligence;

public class EvidenceValidationResult
{
    public string FindingId
    {
        get;
        set;
    } = null!;

    private List<EvidenceValidationStageOutcome> stageResults = [];

    public List<EvidenceValidationStageOutcome> StageResults
    {
        get => stageResults;
        set => stageResults = ContractCollectionDefaults.Coalesce(value);
    }

    public bool OverallPassedIntegrity
    {
        get;
        set;
    }

    public SemanticSupportAssessment? SemanticAssessment
    {
        get;
        set;
    }

    public PublicNetworkAccessVerification? PublicNetworkAccess { get; set; }

    public StorageMinimumTlsVerification? StorageMinimumTls { get; set; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StorageSharedKeyVerification? StorageSharedKeyAccess { get; set; }

    public CitationProbeOutcome CitationProbe { get; set; }

    /// <summary>Source of the semantic assessment. Historical records default to Unknown.</summary>
    public SemanticAssessmentMethod SemanticMethod { get; set; }

    /// <summary>Reason model verification could not complete under the current budget.</summary>
    public string? SemanticVerificationDeferredReason { get; set; }

    public string? CompletenessNotes
    {
        get;
        set;
    }

    public bool Escalated
    {
        get;
        set;
    }

    public EvidenceSupportTier SupportTier
    {
        get;
        set;
    } = EvidenceSupportTier.Unverified;
}
