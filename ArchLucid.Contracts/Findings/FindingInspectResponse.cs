using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Findings;


/// <summary>
/// Read-model for <c>GET /v1/findings/{findingId}/inspect</c> — deterministic explainability without LLM prompt text.
/// </summary>
public sealed class FindingInspectResponse
{
    private string? reasoningSummary;
    private DateTimeOffset? revisitDueUtc;
    private string? provider;
    private string? externalKey;
    private string? externalUrl;
    private string? itsmLinkedTicketsSummary;
    private bool trackedExternally;
    private string? externalTrackingSummary;
    private string? trustLabel;
    private string? trustLabelReason;
    private string? runExecutionModeDisplayLabel;
    private string? runExecutionModeDetail;
    private bool conditionalRiskAcceptanceFindingSuppressed;
    private string? conditionalRiskAcceptanceLifecycleOutcomeWire;
    private Guid? conditionalRiskAcceptanceSuppressingRiskExceptionId;

    public string FindingId
    {
        get;
        init;
    } = string.Empty;

    /// <summary>Source type from the trusted read model for internal authority checks.</summary>
    [JsonIgnore]
    public string? FindingType { get; init; }

    /// <summary>An explicit conclusion hold from the scoped retained finding. Null does not attest coherence.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TemporalConclusionHold { get; init; }

    /// <summary>Structured finding payload when relational <c>PayloadJson</c> was persisted; otherwise JSON null.</summary>
    public JsonElement? TypedPayload
    {
        get;
        init;
    }

    /// <summary>Insight-density gate classification (TB-384); falls back to typed payload when relational column is null.</summary>
    public FindingClassification? Classification
    {
        get;
        init;
    }

    /// <summary>Post-gate routing after insight-density scoring (TB-382); falls back to typed payload when relational column is null.</summary>
    public FindingTreatment? Treatment
    {
        get;
        init;
    }

    /// <summary>
    ///     AS-060 semantic support band overlay when present; otherwise falls back to typed payload
    ///     <c>semanticSupportBand</c>.
    /// </summary>
    public FindingSemanticSupportBand? SemanticSupportBand
    {
        get;
        init;
    }

    /// <summary>
    ///     Coarse severity persisted on the finding record (relational <c>Severity</c> or snapshot model). Used as a fallback
    ///     when <see cref="TypedPayload" /> omits or cannot be mapped to <c>ArchitectureFinding</c> severity.
    /// </summary>
    public FindingSeverity Severity
    {
        get;
        init;
    }

    /// <summary><see langword="false" /> when the relational severity column was null or whitespace (default enum is not a stored fact).</summary>
    public bool SeverityStored
    {
        get;
        init;
    }

    /// <summary>Primary rule identifier (first applied rule id from authority decisioning trace, else first trace rule text).</summary>
    public string? DecisionRuleId
    {
        get;
        init;
    }

    /// <summary>Human-oriented rule label (prefer relational trace rule text when present).</summary>
    public string? DecisionRuleName
    {
        get;
        init;
    }

    private IReadOnlyList<FindingInspectEvidenceItem> evidence = [];

    public IReadOnlyList<FindingInspectEvidenceItem> Evidence
    {
        get => evidence;
        init => evidence = ContractCollectionDefaults.CoalesceReadOnly(value);
    }

    /// <summary>
    /// Best-effort durable audit row written when the authority chain that included this findings snapshot was committed
    /// (<see cref="ArchLucid.Core.Audit.AuditEventTypes.AuthorityCommittedChainPersisted"/>), when SQL audit is enabled.
    /// </summary>
    public Guid? AuditRowId
    {
        get;
        init;
    }

    /// <summary>Authority run that owns the findings snapshot row.</summary>
    public Guid RunId
    {
        get;
        init;
    }

    public string? ManifestVersion
    {
        get;
        init;
    }

    /// <summary>OpenAI / Azure OpenAI deployment name used when the finding was produced (when captured).</summary>
    public string? ModelDeploymentName
    {
        get;
        init;
    }

    /// <summary>Customer-facing model alias from the governed registry (TB-871); never a raw deployment name in buyer UI.</summary>
    public string? ModelAlias
    {
        get;
        init;
    }

    /// <summary>Prompt template semantic version from the agent catalog when captured.</summary>
    public string? PromptTemplateVersion
    {
        get;
        init;
    }

    /// <summary>Agent self-rated confidence for the parent result when bridged into persistence.</summary>
    public double? ConfidenceScore
    {
        get;
        init;
    }

    /// <summary>Deterministic evaluation confidence in [0,100] when computed from harness/reference/trace signals.</summary>
    public int? EvaluationConfidenceScore
    {
        get;
        init;
    }

    /// <summary>Mapped bucket for <see cref="EvaluationConfidenceScore" />.</summary>
    public FindingConfidenceLevel? ConfidenceLevel
    {
        get;
        init;
    }

    public FindingHumanReviewStatus HumanReviewStatus
    {
        get;
        init;
    }

    /// <summary><see langword="false" /> when the relational human-review column was null or whitespace (default enum is not a stored fact).</summary>
    public bool HumanReviewStatusStored
    {
        get;
        init;
    }

    /// <summary>
    /// Ordered list of recommended actions produced by the finding engine.
    /// Populated from <c>dbo.FindingRecommendedActions ORDER BY SortOrder</c>.
    /// Empty when the finding engine produced no explicit actions.
    /// </summary>
    private IReadOnlyList<string> recommendedActions = [];

    public IReadOnlyList<string> RecommendedActions
    {
        get => recommendedActions;
        init => recommendedActions = ContractCollectionDefaults.CoalesceReadOnly(value);
    }

    /// <summary>
    ///     Deterministic 2–3 sentence explanation of why this finding was raised (template-built from persisted metadata;
    ///     no LLM). Null when decision rule, evidence citations, or remediation text are too sparse to summarize.
    /// </summary>
    public string? ReasoningSummary
    {
        get => reasoningSummary;
        init => reasoningSummary = value;
    }

    /// <summary>When true, operators hid this finding from default review lists (<c>dbo.FindingRecords.IsMuted</c>).</summary>
    public bool IsMuted
    {
        get;
        init;
    }

    /// <summary>Justification captured when the finding was muted.</summary>
    public string? MuteReason
    {
        get;
        init;
    }

    /// <summary>Bounded agent reasoning copied into explainability (TB-055).</summary>
    public string? ReasoningTrace
    {
        get;
        init;
    }

    /// <summary>SHA-256 hex digest when <see cref="ReasoningTrace" /> was truncated.</summary>
    public string? ReasoningTraceDigestSha256
    {
        get;
        init;
    }

    /// <summary>Latest TB-058 disposition for this finding in the tenant, if recorded.</summary>
    public FindingDisposition? LatestDisposition
    {
        get;
        init;
    }

    public DateTimeOffset? LatestDispositionOccurredAtUtc
    {
        get;
        init;
    }

    /// <summary>Event id of the current disposition pointer when ADR 0076 CAS is in use.</summary>
    public Guid? LatestDispositionEventId
    {
        get;
        init;
    }

    /// <summary>Row version of the current disposition pointer for optimistic concurrency (ADR 0076).</summary>
    public string? LatestDispositionRowVersionBase64
    {
        get;
        init;
    }

    /// <summary>Reviewer who recorded the current disposition event.</summary>
    public string? LatestDispositionReviewerUserId
    {
        get;
        init;
    }

    /// <summary><see langword="true" /> when an active time-bounded waiver covers this finding.</summary>
    public bool HasActiveWaiver
    {
        get;
        init;
    }

    /// <summary>
    /// <see langword="true" /> when FND-138 durable lifecycle marks the finding suppressed under conditional coverage.
    /// </summary>
    public bool ConditionalRiskAcceptanceFindingSuppressed
    {
        get => conditionalRiskAcceptanceFindingSuppressed;
        init => conditionalRiskAcceptanceFindingSuppressed = value;
    }

    /// <summary>Lifecycle outcome wire when <see cref="ConditionalRiskAcceptanceFindingSuppressed" /> is true.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ConditionalRiskAcceptanceLifecycleOutcomeWire
    {
        get => conditionalRiskAcceptanceLifecycleOutcomeWire;
        init => conditionalRiskAcceptanceLifecycleOutcomeWire = value;
    }

    /// <summary>Active waiver driving suppression when lifecycle marks the finding covered.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ConditionalRiskAcceptanceSuppressingRiskExceptionId
    {
        get => conditionalRiskAcceptanceSuppressingRiskExceptionId;
        init => conditionalRiskAcceptanceSuppressingRiskExceptionId = value;
    }

    public DateTimeOffset? RevisitDueUtc
    {
        get => revisitDueUtc;
        init => revisitDueUtc = value;
    }

    /// <summary>Operator-assigned remediation owner (distinct from disposition reviewer). TB-395.</summary>
    public string? AssignedToUserId
    {
        get;
        init;
    }

    /// <summary>Target remediation completion (distinct from deferral revisit). TB-395.</summary>
    public DateTimeOffset? RemediationDueUtc
    {
        get;
        init;
    }

    public string? Provider
    {
        get => provider;
        init => provider = value;
    }

    public string? ExternalKey
    {
        get => externalKey;
        init => externalKey = value;
    }

    public string? ExternalUrl
    {
        get => externalUrl;
        init => externalUrl = value;
    }

    /// <summary>Semicolon-separated <c>Provider:ExternalKey</c> pairs when multiple correlations exist.</summary>
    public string? ItsmLinkedTicketsSummary
    {
        get => itsmLinkedTicketsSummary;
        init => itsmLinkedTicketsSummary = value;
    }

    /// <summary><see langword="true" /> when at least one ITSM correlation exists for the tenant + finding.</summary>
    public bool TrackedExternally
    {
        get => trackedExternally;
        init => trackedExternally = value;
    }

    /// <summary>Human-readable external ticket summary for filters and badges without client-side correlation joins.</summary>
    public string? ExternalTrackingSummary
    {
        get => externalTrackingSummary;
        init => externalTrackingSummary = value;
    }

    /// <summary>Authoritative trust label for operator inspect surfaces (enriched at read time).</summary>
    public string? TrustLabel
    {
        get => trustLabel;
        init => trustLabel = value;
    }

    /// <summary>Short reason accompanying <see cref="TrustLabel" />.</summary>
    public string? TrustLabelReason
    {
        get => trustLabelReason;
        init => trustLabelReason = value;
    }

    /// <summary>Parent run structural execution mode for server-side trust enrichment (not serialized).</summary>
    [JsonIgnore]
    public StructuralExecutionMode? RunStructuralExecutionMode
    {
        get;
        init;
    }

    /// <summary>Parent run pilot simulator substitution flag for trust enrichment (not serialized).</summary>
    [JsonIgnore]
    public bool? RunRealModeFellBackToSimulator
    {
        get;
        init;
    }

    /// <summary>Persisted run execution mode label for inspect and export surfaces (TB-971).</summary>
    public string? RunExecutionModeDisplayLabel
    {
        get => runExecutionModeDisplayLabel;
        init => runExecutionModeDisplayLabel = value;
    }

    /// <summary>Operator detail for persisted run execution mode (TB-971).</summary>
    public string? RunExecutionModeDetail
    {
        get => runExecutionModeDetail;
        init => runExecutionModeDetail = value;
    }

    /// <summary>Copies this response, applying external link fields and retaining the stored revisit date when no linked date is provided.</summary>
    public FindingInspectResponse CopyWithExternalTracking(RunFindingExternalTrackingProjection tracking)
    {
        ArgumentNullException.ThrowIfNull(tracking);

        FindingInspectResponse copy = ShallowCopy();
        copy.revisitDueUtc = tracking.RevisitDueUtc ?? revisitDueUtc;
        copy.provider = tracking.Provider;
        copy.externalKey = tracking.ExternalKey;
        copy.externalUrl = tracking.ExternalUrl;
        copy.itsmLinkedTicketsSummary = tracking.ItsmLinkedTicketsSummary;
        copy.trackedExternally = tracking.TrackedExternally;
        copy.externalTrackingSummary = tracking.ExternalTrackingSummary;
        return copy;
    }

    /// <summary>Copies this response with the newly computed reasoning summary, which may be null.</summary>
    public FindingInspectResponse CopyWithReasoningSummary(string? summary)
    {
        FindingInspectResponse copy = ShallowCopy();
        copy.reasoningSummary = summary;
        return copy;
    }

    /// <summary>Copies this response with the computed trust label and run-mode display fields.</summary>
    public FindingInspectResponse CopyWithTrustPresentation(
        string? label,
        string? reason,
        string? runModeLabel,
        string? runModeDetail)
    {
        FindingInspectResponse copy = ShallowCopy();
        copy.trustLabel = label;
        copy.trustLabelReason = reason;
        copy.runExecutionModeDisplayLabel = runModeLabel;
        copy.runExecutionModeDetail = runModeDetail;
        return copy;
    }

    public FindingInspectResponse CopyWithConditionalRiskAcceptanceSuppression(
        bool findingSuppressed,
        string? lifecycleOutcomeWire,
        Guid? suppressingRiskExceptionId)
    {
        FindingInspectResponse copy = ShallowCopy();
        copy.conditionalRiskAcceptanceFindingSuppressed = findingSuppressed;
        copy.conditionalRiskAcceptanceLifecycleOutcomeWire = lifecycleOutcomeWire;
        copy.conditionalRiskAcceptanceSuppressingRiskExceptionId = suppressingRiskExceptionId;
        return copy;
    }

    // Keep all unrelated fields, including future additions. Read-only collections are shared as before.
    private FindingInspectResponse ShallowCopy() => (FindingInspectResponse)MemberwiseClone();
}
