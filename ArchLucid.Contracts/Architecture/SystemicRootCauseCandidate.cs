using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>
///     Evidence-bound shared cause suggested from deployment provenance (FND-142). Candidates require independent
///     verification before promotion to confirmed systemic causes.
/// </summary>
public sealed class SystemicRootCauseCandidate
{
    [Required]
    public string CandidateId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Use <see cref="SystemicRootCauseAttributionStatus" /> values.</summary>
    [Required]
    public string AttributionStatus
    {
        get;
        set;
    } = SystemicRootCauseAttributionStatus.Candidate;

    /// <summary>Shared infrastructure cause kind (for example <c>terraformModuleInstance</c>).</summary>
    [Required]
    public string SharedCauseKind
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string SourceDeclarationId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Deployment provenance node id for the shared module instance.</summary>
    [Required]
    public string SharedModuleNodeId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string SharedModuleReferenceId
    {
        get;
        set;
    } = string.Empty;

    private List<string> affectedTerraformResourceNodeIds = [];

    public List<string> AffectedTerraformResourceNodeIds
    {
        get => affectedTerraformResourceNodeIds;
        set => affectedTerraformResourceNodeIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> affectedObservedRuntimeNodeIds = [];

    public List<string> AffectedObservedRuntimeNodeIds
    {
        get => affectedObservedRuntimeNodeIds;
        set => affectedObservedRuntimeNodeIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> evidenceEdgeIds = [];

    /// <summary>Deployment provenance edge ids supporting the shared-module linkage.</summary>
    public List<string> EvidenceEdgeIds
    {
        get => evidenceEdgeIds;
        set => evidenceEdgeIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> attributionGaps = [];

    public List<string> AttributionGaps
    {
        get => attributionGaps;
        set => attributionGaps = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Architecture or operational finding ids whose graph/resource bindings overlap affected runtime ARM ids.</summary>
    private List<string> correlatedFindingIds = [];

    public List<string> CorrelatedFindingIds
    {
        get => correlatedFindingIds;
        set => correlatedFindingIds = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Attack-path ids (inventory snapshot scoped) traversing affected cloud resources.</summary>
    private List<string> correlatedAttackPathIds = [];

    public List<string> CorrelatedAttackPathIds
    {
        get => correlatedAttackPathIds;
        set => correlatedAttackPathIds = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Cut-point ids whose collapsed path sets overlap <see cref="CorrelatedAttackPathIds" />.</summary>
    private List<string> correlatedCutPointIds = [];

    public List<string> CorrelatedCutPointIds
    {
        get => correlatedCutPointIds;
        set => correlatedCutPointIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<SystemicRootCauseCausalVerificationMarker> causalVerificationMarkers = [];

    public List<SystemicRootCauseCausalVerificationMarker> CausalVerificationMarkers
    {
        get => causalVerificationMarkers;
        set => causalVerificationMarkers = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>
    ///     True when correlated cut-point evidence may inform promotion subject to human review when not confirmed.
    /// </summary>
    public bool CutPointPromotionEligible
    {
        get;
        set;
    }

    /// <summary>
    ///     True when attribution is not confirmed but cut-point promotion should route through human override.
    /// </summary>
    public bool HumanReviewOverrideRecommended
    {
        get;
        set;
    }
}