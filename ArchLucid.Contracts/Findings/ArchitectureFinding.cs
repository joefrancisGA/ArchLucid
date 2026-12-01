using System.Text.Json.Serialization;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Findings;

public sealed class ArchitectureFinding
{
    public string FindingId
    {
        get;
        set;
    } = Guid.NewGuid().ToString("N");

    public AgentType SourceAgent
    {
        get;
        set;
    }

    public FindingSeverity Severity
    {
        get;
        set;
    } = FindingSeverity.Info;

    /// <summary>False when agent JSON omitted <c>severity</c> (default enum is not a stored fact).</summary>
    public bool SeverityStored
    {
        get;
        set;
    } = true;

    /// <summary>False when agent JSON omitted <c>sourceAgent</c> (default enum is not a stored fact).</summary>
    public bool SourceAgentStored
    {
        get;
        set;
    } = true;

    /// <summary>Optional self-rated confidence from the producing agent when mapped from <c>AgentResult</c>.</summary>
    public double? ConfidenceScore
    {
        get;
        set;
    }

    /// <summary>Deterministic 0–100 evaluation score from harness / reference-case / trace completeness (nullable for backwards compatibility).</summary>
    public int? EvaluationConfidenceScore
    {
        get;
        set;
    }

    /// <summary>Mapped coarse bucket for <see cref="EvaluationConfidenceScore" />.</summary>
    public FindingConfidenceLevel? ConfidenceLevel
    {
        get;
        set;
    }

    private string category = string.Empty;

    public string Category
    {
        get => category;
        set => category = ContractCollectionDefaults.CoalesceRequired(value);
    }

    private string message = string.Empty;

    public string Message
    {
        get => message;
        set => message = ContractCollectionDefaults.CoalesceRequired(value);
    }

    /// <summary>Optional short rationale for reviewers (LLM or rules may populate; omit when unknown).</summary>
    public string? ReasoningTrace
    {
        get;
        set;
    }

    /// <summary>When true, operators hid this finding from default review surfaces (SQL <c>dbo.FindingRecords.IsMuted</c>).</summary>
    public bool IsMuted
    {
        get;
        set;
    }

    /// <summary>Operator justification when <see cref="IsMuted" /> is true.</summary>
    public string? MuteReason
    {
        get;
        set;
    }

    private List<string> evidenceRefs = [];

    public List<string> EvidenceRefs
    {
        get => evidenceRefs;
        set => evidenceRefs = ContractCollectionDefaults.Coalesce(value);
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AgentInventoryFindingClaim? InventoryClaim { get; set; }

    /// <summary>Issued by the scoped verifier. Intentionally ignored by the model JSON converter.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AgentInventoryFindingReceipt? InventoryVerification { get; set; }

    /// <summary>Optional minimal IaC remediation snippet (for example, Azure Bicep) generated for this finding.</summary>
    public string? IacStub
    {
        get;
        set;
    }

    /// <summary>Tenant-adjusted projected USD savings when populated by the ROI pipeline.</summary>
    public decimal? EstimatedUsdSavings
    {
        get;
        set;
    }

    /// <summary>Optional policy-pack rule identifier when the finding maps to a curated pack rule.</summary>
    public string? PolicyRuleId
    {
        get;
        set;
    }

    /// <summary>
    ///     Whether the finding is governance-blocking (<see cref="FindingEnforcementTier.PolicyViolation" />)
    ///     or opt-in baseline guidance (<see cref="FindingEnforcementTier.Advisory" />).
    /// </summary>
    public FindingEnforcementTier EnforcementTier
    {
        get;
        set;
    } = FindingEnforcementTier.PolicyViolation;

    /// <summary>False when agent JSON omitted <c>enforcementTier</c> (default enum is not a stored fact).</summary>
    public bool EnforcementTierStored
    {
        get;
        set;
    } = true;

    /// <summary>Deterministic or LLM-refined insight-density score in [0, 100] (TB-382).</summary>
    public int? InsightDensityScore
    {
        get;
        set;
    }

    /// <summary>Post-gate routing after insight-density scoring (TB-382).</summary>
    public FindingTreatment? Treatment
    {
        get;
        set;
    }

    /// <summary>Whether this observation is a decision-grade finding or checklist coverage (TB-384).</summary>
    public FindingClassification? Classification
    {
        get;
        set;
    }

    /// <summary>Semantic support band for Working career surfaces (AS-059 / ADR 0085).</summary>
    public FindingSemanticSupportBand? SemanticSupportBand
    {
        get;
        set;
    }

    /// <summary>
    ///     Overlay scorer stamp when a persisted band overlay exists (AS-060 / ADR 0099).
    ///     Heuristic emit is <c>as057-v1</c>; Real finalize LLM overlay is <c>as099-llm-finalize-v1</c>.
    /// </summary>
    public string? SemanticSupportBandScorerVersion
    {
        get;
        set;
    }

    /// <summary>LLM-derived rationale for why the insight is not generic (TB-382; Phase 2).</summary>
    public string? WhyThisIsNotGeneric
    {
        get;
        set;
    }

    /// <summary>LLM-derived principal-architect value statement (TB-382; Phase 2).</summary>
    public string? PrincipalArchitectValue
    {
        get;
        set;
    }

    /// <summary>LLM-derived decision consequence when the insight is acted on or ignored (TB-382; Phase 2).</summary>
    public string? DecisionConsequence
    {
        get;
        set;
    }

    /// <summary>Authoritative trust label string for operator review surfaces (run-detail enrichment).</summary>
    public string? TrustLabel
    {
        get;
        set;
    }

    /// <summary>Short reason accompanying <see cref="TrustLabel" />.</summary>
    public string? TrustLabelReason
    {
        get;
        set;
    }
}
