using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Compliance.Loaders;
using ArchLucid.Decisioning.Compliance.Models;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Models;
using ArchLucid.KnowledgeGraph.Models;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Findings;

/// <summary>FND-100: Tenant Entra privileged phishing-resistant MFA posture from scoped offline exports. No enforcement.</summary>
public sealed class EntraPrivilegedMfaFindingEngine(
    IScopeContextProvider scopeContextProvider,
    IAzureExtractorPackageRepository packageRepository,
    IComplianceRulePackProvider rulePackProvider,
    TimeProvider clock,
    IOptions<RoiCostEvidenceFreshnessOptions> freshnessOptions,
    IOptions<EntraPrivilegedMfaFindingOptions> options) : IEffectfulFindingEngine
{
    internal const string PostureTheme = "entra-privileged-mfa-posture";

    public const string RegisteredEngineType = "entra-privileged-mfa";

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAzureExtractorPackageRepository _packageRepository =
        packageRepository ?? throw new ArgumentNullException(nameof(packageRepository));

    private readonly IComplianceRulePackProvider _rulePackProvider =
        rulePackProvider ?? throw new ArgumentNullException(nameof(rulePackProvider));

    private readonly TimeProvider _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    private readonly RoiCostEvidenceFreshnessOptions _freshnessOptions =
        freshnessOptions?.Value ?? throw new ArgumentNullException(nameof(freshnessOptions));

    private readonly EntraPrivilegedMfaFindingOptions _options =
        options?.Value ?? throw new ArgumentNullException(nameof(options));

    public string EngineType => RegisteredEngineType;

    public string Category => "Security";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(
        GraphSnapshot graphSnapshot,
        FindingAnalysisContext? analysisContext,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(graphSnapshot);

        if (!_options.Enabled)
            return [];

        _ = EffectfulFindingEngineCollectionFreshness.ResolvePinnedCollectionUtcOrThrow(
            analysisContext,
            CloudProvider.Azure);

        if (EffectfulFindingEngineCollectionFreshness.ShouldSuppressInventoryFindingsForAzure(
                analysisContext,
                _clock.GetUtcNow().UtcDateTime,
                _freshnessOptions.StaleAfterDays))
        {
            return [];
        }

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        AzureExtractorPackageDownloadRecord? download =
            await EffectfulFindingEngineEvidenceLoader.TryResolveAzureDownloadAsync(
                _packageRepository,
                scope,
                analysisContext,
                ct).ConfigureAwait(false);

        if (download is null || download.PackageBytes.Length == 0)
            return [];

        EntraPrivilegedMfaPackageContext package =
            EntraPrivilegedMfaPackageContextLoader.Load(download.PackageBytes);

        bool conditionalAccessPoliciesFilePresent = package.ConditionalAccessPoliciesCollected;
        bool conditionalAccessPoliciesUsable = conditionalAccessPoliciesFilePresent;
        bool conditionalAccessPoliciesUnparseable = false;
        bool phishingResistantRequired = false;

        if (conditionalAccessPoliciesFilePresent)
        {
            if (!EntraConditionalAccessPrivilegedMfaParser.TryRequiresPhishingResistantMfaForPrivileged(
                    package.ConditionalAccessPoliciesJson,
                    out phishingResistantRequired))
            {
                conditionalAccessPoliciesUsable = false;
                conditionalAccessPoliciesUnparseable = true;
            }
        }

        EntraPrivilegedMfaEvidenceReview.Verdict verdict = EntraPrivilegedMfaEvidenceReview.Evaluate(
            package.DirectoryRoleAssignmentsCollected,
            conditionalAccessPoliciesUsable,
            phishingResistantRequired);

        if (verdict == EntraPrivilegedMfaEvidenceReview.Verdict.Compliant)
            return [];

        ComplianceRulePack rulePack = await _rulePackProvider.GetRulePackAsync(ct).ConfigureAwait(false);
        HashSet<string> activeRuleIds = DeclarationSignalPolicyKeyMap.CollectActiveRuleIds(rulePack);

        if (!DeclarationSignalPolicyGate.ShouldEmitTheme(PostureTheme, activeRuleIds))
            return [];

        string? policyRuleId = DeclarationSignalPolicyGate.TryGetPolicyRuleId(PostureTheme, activeRuleIds);

        return
        [
            BuildFinding(
                verdict,
                policyRuleId,
                package.DirectoryRoleAssignmentsCollected,
                conditionalAccessPoliciesFilePresent,
                conditionalAccessPoliciesUnparseable),
        ];
    }

    private static Finding BuildFinding(
        EntraPrivilegedMfaEvidenceReview.Verdict verdict,
        string? policyRuleId,
        bool directoryRoleAssignmentsCollected,
        bool conditionalAccessPoliciesFilePresent,
        bool conditionalAccessPoliciesUnparseable)
    {
        bool insufficient = verdict == EntraPrivilegedMfaEvidenceReview.Verdict.InsufficientEvidence;

        string requirementText = insufficient
            ? BuildInsufficientEvidenceRequirementText(
                directoryRoleAssignmentsCollected,
                conditionalAccessPoliciesFilePresent,
                conditionalAccessPoliciesUnparseable)
            : "Enabled Conditional Access policies in the export do not require phishing-resistant MFA for privileged directory roles.";

        string title = insufficient
            ? "Entra privileged MFA posture: insufficient export evidence"
            : "Entra privileged MFA posture: phishing-resistant MFA not required for privileged roles";

        List<string> rulesApplied = policyRuleId is null
            ? [RegisteredEngineType, PostureTheme]
            : [policyRuleId, PostureTheme, RegisteredEngineType];

        List<string> evidenceRefs = [];
        FindingEvidenceRefs.TryAppendPolicyRuleId(evidenceRefs, policyRuleId);

        return new Finding
        {
            FindingSchemaVersion = FindingsSchema.CurrentFindingVersion,
            FindingType = "EntraPrivilegedMfaFinding",
            Category = "Security",
            EngineType = RegisteredEngineType,
            Severity = FindingSeverity.Warning,
            Title = title,
            Rationale =
                "Read-only review of authorized Entra exports in the pinned Azure inventory package; no live Graph enforcement.",
            EvidenceRefs = evidenceRefs,
            PayloadType = nameof(RequirementFindingPayload),
            Payload = new RequirementFindingPayload
            {
                RequirementName = "Privileged access MFA posture (offline export)",
                RequirementText = requirementText,
                IsMandatory = false,
            },
            PolicyRuleId = policyRuleId,
            Trace = new ExplainabilityTrace
            {
                RulesApplied = rulesApplied,
                DecisionsTaken =
                [
                    insufficient
                        ? "Held Entra privileged MFA posture at insufficient evidence — required export companions were missing or unreadable."
                        : "Marked Entra privileged MFA posture non-compliant from Conditional Access export signals.",
                ],
                Notes =
                [
                    $"Theme: {PostureTheme}",
                    "Compliant posture never emits a pass finding; absence of a row is not proof of MFA enforcement.",
                ],
            },
        };
    }

    private static string BuildInsufficientEvidenceRequirementText(
        bool directoryRoleAssignmentsCollected,
        bool conditionalAccessPoliciesFilePresent,
        bool conditionalAccessPoliciesUnparseable)
    {
        List<string> gaps = [];

        if (!directoryRoleAssignmentsCollected)
            gaps.Add("directory-role-assignments.json (missing or unreadable)");

        if (!conditionalAccessPoliciesFilePresent)
            gaps.Add("conditional-access-policies.json (missing)");
        else if (conditionalAccessPoliciesUnparseable)
            gaps.Add("conditional-access-policies.json (unreadable or unparseable)");

        string gapList = gaps.Count > 0
            ? string.Join("; ", gaps)
            : "required Entra export companions (missing or unreadable)";

        return "Entra privileged MFA posture cannot be reviewed: the scoped Azure extractor package lacks readable "
               + gapList
               + ". This is not evidence of compliance.";
    }
}