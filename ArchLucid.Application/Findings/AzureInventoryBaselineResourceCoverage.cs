using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.ArtifactSynthesis.Classifiers;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Application.Findings;

/// <summary>Captures coverage in the existing baseline classifier iteration, without re-running analysis.</summary>
internal sealed class AzureInventoryBaselineResourceCoverage(AnalyticalCapabilityRegistry registry, Binding binding,
    IReadOnlySet<string> activeRuleIds, EventGridEvidenceCompletenessPackageContext eventGridPackage)
{
    private readonly Engine _engine = new(AzureInventorySecurityBaselineFindingEngine.CapabilityRelease, CloudProvider.Azure,
        AzureInventoryBaselineAnalyticalCapability.ExtractorResourcesSchema,
        typeof(AzureInventorySecurityBaselineFindingEngine).Module.ModuleVersionId);
    private readonly List<Resource> _resources = [];
    private readonly List<Receipt> _receipts = [];
    private readonly AzureStorageBlobObservationConflicts _blobConflicts = new();
    private int _nextRowIndex;


    private const string DataProtection = "data-protection";
    private const string ApimCredentialPosture = "api-management-credential-posture";
    private const string NetworkIsolation = "network-isolation";
    private const string MachineLearningWorkspaceType = "Microsoft.MachineLearningServices/workspaces";

    public static AzureInventoryBaselineResourceCoverage? TryCreate(AnalyticalCapabilityRegistry registry, ScopeContext scope,
        Guid packageId, string resourcesJson, IReadOnlySet<string> activeRuleIds,
        EventGridEvidenceCompletenessPackageContext? eventGridPackage = null)
    {
        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty || packageId == Guid.Empty)
            return null;

        var binding = new Binding(ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(scope), packageId),
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(resourcesJson))));
        return new(registry, binding, activeRuleIds, eventGridPackage ?? EventGridEvidenceCompletenessPackageContext.Empty);
    }

    public void Record(JsonElement row, InventorySecurityBaselineFinding? finding)
    {
        int rowIndex = _nextRowIndex++;
        string identity = Text(row, "resourceId");
        string type = Text(row, "resourceType");
        string name = Text(row, "name");
        _resources.Add(new(identity, type,
            string.IsNullOrWhiteSpace(name) ? null : name));

        if (string.IsNullOrWhiteSpace(identity) || string.IsNullOrWhiteSpace(type))
            return;

        _ = row.TryGetProperty("properties", out var properties);

        if (DeclarationSignalPolicyGate.ShouldEmitTheme(DataProtection, activeRuleIds)
            && ReadBlobAccess(properties) is bool value)
            _blobConflicts.Observe(identity, type, value, rowIndex);

        var rules = registry.Registrations.FirstOrDefault(r => r.Deployment.Release == _engine.Release)?.Declaration.Rules ?? [];

        foreach (var rule in rules.Where(r => string.Equals(r.ResourceType, type, StringComparison.OrdinalIgnoreCase)))
        {
            Dictionary<string, bool> observations = new(StringComparer.Ordinal) { ["azure.scoped-inventory-resource"] = true };

            if (rule.SecurityDimension == "event-grid-local-authentication")
            {
                RecordEventGridLocalAuthentication(identity, properties, finding, rule.SecurityDimension, observations);
                continue;
            }

            if (rule.SecurityDimension == NetworkIsolation
                && string.Equals(type, MachineLearningWorkspaceType, StringComparison.OrdinalIgnoreCase))
            {
                RecordMachineLearningWorkspaceNetworkIsolation(identity, properties, finding, rule.SecurityDimension, observations);
                continue;
            }

            bool understood = rule.SecurityDimension switch
            {
                DataProtection => ReadBlobAccess(properties) is not null,
                ApimCredentialPosture => AzureInventorySecurityBaselineClassifier.EvaluateApiManagementCredentialPosture(properties)
                    != AzureInventorySecurityBaselineClassifier.ApimCredentialPosture.InsufficientEvidence,
                _ => false,
            };

            if (understood)
            {
                string evidence = rule.SecurityDimension switch
                {
                    DataProtection => AzureInventoryBaselineAnalyticalCapability.StorageBlobObservationSource,
                    ApimCredentialPosture => AzureInventoryBaselineAnalyticalCapability.ApimCredentialPostureObservationSource,
                    _ => string.Empty,
                };

                if (evidence.Length > 0)
                    observations[evidence] = true;
            }

            var observed = AzureInventoryBaselineAnalyticalCapability.WithEffectivePolicy(rule.SecurityDimension, activeRuleIds, observations);
            // The existing policy fact determines applicability. A finding emitted for unknown input is not proof of evaluated coverage.
            _receipts.Add(new(binding, _engine, identity, rule.SecurityDimension, observed,
                understood ? Execution.Completed : Execution.Partial,
                understood ? finding is not null && finding.ControlFamily == rule.SecurityDimension ? 1 : 0 : null));
        }
    }

    private void RecordEventGridLocalAuthentication(string identity, JsonElement properties,
        InventorySecurityBaselineFinding? finding, string dimension, Dictionary<string, bool> observations)
    {
        var posture = AzureInventorySecurityBaselineClassifier.EvaluateEventGridLocalAuthentication(properties);
        bool localAuthUnderstood =
            posture != AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.InsufficientEvidence;

        EventGridEvidenceCompletenessInput input = EventGridEvidenceCompletenessInputBuilder.BuildForPublisher(
            identity,
            posture,
            eventGridPackage);
        EventGridEvidenceCompletenessReview.Verdict verdict = EventGridEvidenceCompletenessReview.Evaluate(
            input.LocalAuthentication,
            input.SubscriptionCollectionStatus,
            input.DestinationAuthenticationUnverified,
            input.PublisherEnumerationDenied);

        if (localAuthUnderstood)
            observations[AzureInventoryBaselineAnalyticalCapability.EventGridLocalAuthObservationSource] = true;

        if (verdict == EventGridEvidenceCompletenessReview.Verdict.SatisfiedForReviewedScope)
            observations[AzureInventoryBaselineAnalyticalCapability.EventGridSubscriptionCollectionObservationSource] = true;

        Execution execution = verdict switch
        {
            EventGridEvidenceCompletenessReview.Verdict.SatisfiedForReviewedScope => Execution.Completed,
            EventGridEvidenceCompletenessReview.Verdict.LocalAuthenticationNonCompliant => Execution.Completed,
            _ => Execution.Partial,
        };

        int? findingCount = !localAuthUnderstood
            ? null
            : finding is not null && finding.ControlFamily == dimension ? 1 : 0;

        var observed = AzureInventoryBaselineAnalyticalCapability.WithEffectivePolicy(dimension, activeRuleIds, observations);
        _receipts.Add(new(binding, _engine, identity, dimension, observed, execution, findingCount));
    }

    private void RecordMachineLearningWorkspaceNetworkIsolation(string identity, JsonElement properties,
        InventorySecurityBaselineFinding? finding, string dimension, Dictionary<string, bool> observations)
    {
        bool workspaceCollectionSucceeded = properties.ValueKind == JsonValueKind.Object;
        AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture posture =
            AzureInventorySecurityBaselineClassifier.EvaluateMachineLearningWorkspaceIsolation(properties);
        bool signalsUnderstood =
            posture != AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.InsufficientEvidence;

        AzureMachineLearningWorkspaceIsolationReview.Verdict verdict =
            AzureMachineLearningWorkspaceIsolationReview.Evaluate(posture, workspaceCollectionSucceeded);

        if (signalsUnderstood)
            observations[AzureInventoryBaselineAnalyticalCapability.MachineLearningWorkspaceNetworkIsolationObservationSource] = true;

        Execution execution = verdict switch
        {
            AzureMachineLearningWorkspaceIsolationReview.Verdict.SatisfiedForReviewedScope => Execution.Completed,
            AzureMachineLearningWorkspaceIsolationReview.Verdict.PublicNetworkNonCompliant => Execution.Completed,
            AzureMachineLearningWorkspaceIsolationReview.Verdict.OutboundNotRestricted => Execution.Completed,
            _ => Execution.Partial,
        };

        int? findingCount = !workspaceCollectionSucceeded || !signalsUnderstood
            ? null
            : finding is not null && finding.ControlFamily == dimension ? 1 : 0;

        var observed = AzureInventoryBaselineAnalyticalCapability.WithEffectivePolicy(dimension, activeRuleIds, observations);
        _receipts.Add(new(binding, _engine, identity, dimension, observed, execution, findingCount));
    }

    public bool IsDisputed(InventorySecurityBaselineFinding finding) =>
        finding.ControlFamily == DataProtection && _blobConflicts.IsDisputed(finding.ResourceId, finding.ResourceType);

    public Report Assess(CancellationToken cancellationToken) => _blobConflicts.Apply(
        new ResourceAnalysisCoverageEvaluator(registry).Assess(
            binding, new(binding, Capture.Complete, _resources), _engine, _receipts, cancellationToken),
        cancellationToken);

    public RecordedResourceContradictions? BuildRecordedContradictions(FindingAnalysisContext context) =>
        AzureStorageCaptureConflictNotes.Create(binding, context.RunId, context.ContextSnapshotId,
            _blobConflicts.RecordedConflicts);

    private static bool? ReadBlobAccess(JsonElement properties)
    {
        if (properties.ValueKind != JsonValueKind.Object
            || !properties.TryGetProperty("allowBlobPublicAccess", out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String when string.Equals(value.GetString(), "true", StringComparison.OrdinalIgnoreCase) => true,
            JsonValueKind.String when string.Equals(value.GetString(), "false", StringComparison.OrdinalIgnoreCase) => false,
            _ => null,
        };
    }

    private static string Text(JsonElement row, string property) => row.ValueKind == JsonValueKind.Object
        && row.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString() ?? string.Empty : string.Empty;
}
