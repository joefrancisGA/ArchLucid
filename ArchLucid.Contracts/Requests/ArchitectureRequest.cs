using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Requests;

/// <summary>
///     Describes a request for an architecture analysis run. Contains all input signals
///     an AI agent needs to propose and evaluate a target architecture, including the system
///     description, constraints, evidence documents, policy references, and topology hints.
/// </summary>
public sealed class ArchitectureRequest
{
    /// <summary>Stable client-supplied identifier for this request (max 64 characters).</summary>
    [Required]
    public string RequestId
    {
        get;
        set;
    } = Guid.NewGuid().ToString("N");

    /// <summary>
    ///     Natural-language description of the system and what the architecture must achieve.
    ///     Minimum <see cref="ArchitectureRequestFieldLimits.MinDescriptionLength" /> characters;
    ///     maximum <see cref="ArchitectureRequestFieldLimits.MaxDescriptionLength" /> characters.
    /// </summary>
    [Required]
    [MinLength(ArchitectureRequestFieldLimits.MinDescriptionLength)]
    [MaxLength(ArchitectureRequestFieldLimits.MaxDescriptionLength)]
    public string Description
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Short name for the system being designed (e.g. <c>OrderService</c>).</summary>
    [Required]
    public string SystemName
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Target deployment environment (e.g. <c>prod</c>, <c>staging</c>).</summary>
    [Required]
    public string Environment
    {
        get;
        set;
    } = "prod";

    /// <summary>Primary cloud provider for the target architecture, or <see cref="CloudProvider.None" /> for evidence-only reviews.</summary>
    [Required]
    public CloudProvider CloudProvider
    {
        get;
        set;
    } = CloudProvider.None;

    private List<string> constraints = [];

    /// <summary>Hard constraints the architecture must satisfy (max 50 items).</summary>
    public List<string> Constraints
    {
        get => constraints;
        set => constraints = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> requiredCapabilities = [];

    /// <summary>Capabilities the architecture is required to support (max 50 items).</summary>
    public List<string> RequiredCapabilities
    {
        get => requiredCapabilities;
        set => requiredCapabilities = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> assumptions = [];

    /// <summary>Assumptions that agents may rely on when proposing the architecture (max 50 items).</summary>
    public List<string> Assumptions
    {
        get => assumptions;
        set => assumptions = ContractCollectionDefaults.Coalesce(value);
    }

    private List<ActorDescriptor> draftActors = [];

    /// <summary>Structured actors from draft intake projected for graph materialization (TB-2344).</summary>
    [JsonPropertyName("draftActors")]
    public List<ActorDescriptor> DraftActors
    {
        get => draftActors;
        set => draftActors = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Confirmed structured-brief quality attribute snapshot (TB-2345).</summary>
    [JsonPropertyName("qualityAttributeSnapshot")]
    public string? QualityAttributeSnapshot
    {
        get;
        set;
    }

    /// <summary>Confirmed structured-brief failure-mode note snapshot (TB-2345).</summary>
    [JsonPropertyName("failureModeNoteSnapshot")]
    public string? FailureModeNoteSnapshot
    {
        get;
        set;
    }

    /// <summary>
    ///     Version string of an existing manifest that agents should use as a baseline when
    ///     proposing incremental changes. <see langword="null" /> for greenfield runs.
    /// </summary>
    public string? PriorManifestVersion
    {
        get;
        set;
    }

    /// <summary>
    ///     Free-text requirements supplementing the description (max 100 items, each max
    ///     <see cref="ArchitectureRequestFieldLimits.MaxInlineRequirementLength" /> characters).
    /// </summary>
    private List<string> inlineRequirements = [];

    public List<string> InlineRequirements
    {
        get => inlineRequirements;
        set => inlineRequirements = ContractCollectionDefaults.Coalesce(value);
    }

    private List<ContextDocumentRequest> documents = [];

    /// <summary>
    ///     Attached reference documents (e.g. ADRs, RFCs, runbooks) provided as context for agents.
    ///     Max 50 documents.
    /// </summary>
    public List<ContextDocumentRequest> Documents
    {
        get => documents;
        set => documents = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> policyReferences = [];

    /// <summary>References to policy packs that must be evaluated against the proposed architecture (max 100 items).</summary>
    public List<string> PolicyReferences
    {
        get => policyReferences;
        set => policyReferences = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> topologyHints = [];

    /// <summary>Hints about which topology patterns to prefer or avoid (max 100 items).</summary>
    public List<string> TopologyHints
    {
        get => topologyHints;
        set => topologyHints = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> securityBaselineHints = [];

    /// <summary>Hints about security baseline requirements for the architecture (max 100 items).</summary>
    public List<string> SecurityBaselineHints
    {
        get => securityBaselineHints;
        set => securityBaselineHints = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Optional precondition that the Azure extractor package already uploaded for this review is current in its scope.</summary>
    public Guid? ExpectedAzureEvidencePackageId { get; set; }

    private List<InfrastructureDeclarationRequest> infrastructureDeclarations = [];

    /// <summary>
    ///     Existing infrastructure declarations (IaC, service mesh config, etc.) that agents
    ///     should incorporate or reason about (max 50 items).
    /// </summary>
    public List<InfrastructureDeclarationRequest> InfrastructureDeclarations
    {
        get => infrastructureDeclarations;
        set => infrastructureDeclarations = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Indicates if this request has been archived by the user.</summary>
    public bool IsArchived
    {
        get;
        set;
    }

    /// <summary>Optional per-request cap on model output tokens for agent completions.</summary>
    public int? MaxTokensOverride
    {
        get;
        set;
    }

    /// <summary>
    ///     Optional client channel label (for example <c>wizard</c> or <c>cli</c>) used for pilot funnel telemetry; persisted in
    ///     request JSON.
    /// </summary>
    public string? RequestSource
    {
        get;
        set;
    }

    /// <summary>
    ///     When <see cref="RequestSource" /> is <c>wizard</c>, optional preset token (<c>greenfield</c>, <c>modernize</c>,
    ///     <c>blank</c>) for wizard-to-commit histogram tagging.
    /// </summary>
    public string? WizardPresetUsed
    {
        get;
        set;
    }

    /// <summary>
    ///     Socratic intake provenance copied from <c>DraftRequestDocument.TransparencyTrail</c> when
    ///     <see cref="RequestSource" /> is <c>draft-intake</c> (ADR 0048 / ADR 0050).
    /// </summary>
    public TransparencyTrail? IntakeTransparencyTrail
    {
        get;
        set;
    }

    private Dictionary<string, string> intakeQuestionAnswers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     L0 MUST question answers supplied by Quick start or other direct CreateRun paths (TB-2283).
    ///     Question keys are case-insensitive.
    /// </summary>
    [JsonPropertyName("intakeQuestionAnswers")]
    public Dictionary<string, string> IntakeQuestionAnswers
    {
        get => intakeQuestionAnswers;
        set
        {
            if (value is null || value.Comparer.Equals(StringComparer.OrdinalIgnoreCase))
            {
                intakeQuestionAnswers = ContractCollectionDefaults.CoalesceStringDictionaryOrdinalIgnoreCase(value);
                return;
            }

            Dictionary<string, string> answers = new(value.Count, StringComparer.OrdinalIgnoreCase);
            foreach ((string key, string answer) in value)
            {
                if (!answers.TryAdd(key, answer))
                    throw new JsonException("Intake question answer keys must be unique, ignoring case.");
            }

            intakeQuestionAnswers = answers;
        }
    }

    /// <summary>
    ///     Explicit create-vs-review intent from homepage CTAs (<see cref="Common.ArchitectureWorkflowIntent" />).
    ///     Persisted in request JSON for package-origin derivation at run create (TB-740).
    /// </summary>
    public string? WorkflowIntent
    {
        get;
        set;
    }

    /// <summary>
    ///     Optional per-review governed execution profile override (<c>Economy</c>, <c>Balanced</c>, <c>HighAssurance</c>);
    ///     resolved server-side at run create (TB-870). Invalid values fail closed to the workspace default.
    /// </summary>
    public string? ModelExecutionProfileOverride
    {
        get;
        set;
    }

    /// <summary>
    ///     Optional per-review curated engine alias override (TB-2110); must be within the workspace allowed set.
    /// </summary>
    public string? ModelAliasOverride
    {
        get;
        set;
    }

    /// <summary>
    ///     Server-resolved effective alias id frozen at run create for execution routing (TB-2110).
    /// </summary>
    public string? EffectiveModelAliasId
    {
        get;
        set;
    }

    /// <summary>
    ///     Prior committed run id for re-review, compare spawn, and semantic inheritance (TB-2350).
    /// </summary>
    [JsonPropertyName("priorRunId")]
    public string? PriorRunId
    {
        get;
        set;
    }
}
