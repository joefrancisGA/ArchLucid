using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.AzureExtractor;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowPolicy;

/// <summary>Read-only Azure baseline assessment of a pinned extractor package, not a live policy simulation.</summary>
public static class AzurePolicyBaselineAssessment
{
    public static AzurePolicyBaselineReport Assess(byte[] packageBytes, DateTimeOffset asOf)
    {
        ArgumentNullException.ThrowIfNull(packageBytes);
        if (packageBytes.LongLength is 0 or > SecureNowQuestionDispositions.SecureNowOfflineQuestionReplay.MaximumZipBytes)
            throw new InvalidDataException("Offline ZIP size is invalid or exceeds 128 MiB.");

        using MemoryStream stream = new(packageBytes, writable: false);
        AzureExtractorZipValidationResult validation = AzureExtractorPackageZipValidator.Validate(stream);
        if (!validation.IsValid)
            throw new InvalidDataException(validation.ErrorDetail ?? "Invalid Azure extractor ZIP.");

        stream.Position = 0;
        var (manifest, error) = AzureExtractorManifestReader.TryReadNormalizedFromZip(stream);
        if (manifest is null)
            throw new InvalidDataException(error ?? "Cannot read Azure extractor manifest.");

        // The existing offline evidence path supports one subscription per archive.
        if (!Guid.TryParse(manifest.SubscriptionId, out Guid subscriptionId) || subscriptionId == Guid.Empty)
            throw new InvalidDataException("Azure baseline assessment requires a subscription-scoped extractor package.");

        string subscriptionScope = $"/subscriptions/{subscriptionId:D}";
        stream.Position = 0;
        AzureExtractorPackageInventoryReadResult inventory = AzureExtractorPackageInventoryReader.TryReadFromZip(stream);
        if (!inventory.Succeeded)
            throw new InvalidDataException(inventory.Error ?? "Cannot read Azure inventory.");

        bool fresh = AzurePolicyBaselineEvidence.IsFresh(manifest.CollectionTimestamp, asOf);
        using JsonDocument? policy = AzurePolicyBaselineEvidence.ReadCompanion(packageBytes, "policy.json");
        using JsonDocument? compliance = AzurePolicyBaselineEvidence.ReadCompanion(packageBytes, "policy-compliance.json");
        using JsonDocument? dependencies = AzurePolicyBaselineEvidence.ReadCompanion(
            packageBytes, AzureExtractorPackageZipEntryNames.DependencyObservations);

        AzurePolicyBaselineEvidence evidence = new(inventory.PolicyAssignments, policy, compliance,
            subscriptionScope, manifest.CollectionTimestamp, asOf);
        var dependenciesByResource = AzurePolicyBaselineDependencies.Index(dependencies, manifest.CollectionTimestamp, asOf);

        List<AzurePolicyBaselineResourceAssessment> resources = [];
        foreach (var group in inventory.Resources
                     .Where(r => ArmResourceIdNormalizer.IsDescendantOf(r.AzureResourceId, subscriptionScope))
                     .GroupBy(r => ArmResourceIdNormalizer.Normalize(r.AzureResourceId))
                     .OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            AzureExtractorExtendedResourceRow resource = group.First();
            AzurePolicyBaselineControl[] controls = AzurePolicyBaselineSettings.ForResource(resource.ResourceType);
            if (controls.Length == 0)
                continue;

            AzureExtractorExtendedResourceRow? observed = fresh && group.Count() == 1 ? resource : null;
            var resourceDependencies = dependenciesByResource[group.Key];
            foreach (AzurePolicyBaselineControl control in controls)
            {
                resources.Add(new(group.Key, control, AzurePolicyBaselineSettings.Evaluate(control, observed?.Properties),
                    fresh ? evidence.AssessAssignments(group.Key, control, observed) : [],
                    AzurePolicyBaselineDependencies.Assess(control, resourceDependencies)));
            }
        }

        return new(Convert.ToHexStringLower(SHA256.HashData(packageBytes)), manifest.CollectionTimestamp, asOf,
            fresh, resources);
    }
}

public sealed record AzurePolicyBaselineReport(
    string PackageSha256,
    DateTimeOffset CapturedAt,
    DateTimeOffset AssessedAt,
    bool PackageEvidenceFresh,
    IReadOnlyList<AzurePolicyBaselineResourceAssessment> Assessments);

public sealed record AzurePolicyBaselineResourceAssessment(
    string ResourceId,
    AzurePolicyBaselineControl Control,
    AzurePolicyBaselineCompliance ActualConfiguration,
    IReadOnlyList<AzurePolicyBaselineAssignmentAssessment> ObservedAssignments,
    AzurePolicyBaselineDependencyAssessment Dependencies);

public sealed record AzurePolicyBaselineAssignmentAssessment(
    string AssignmentId,
    string? Scope,
    string? DefinitionReferenceId,
    bool? Inherited,
    AzurePolicyBaselineEffect ConfiguredEffect,
    AzurePolicyBaselineEnforcementMode EnforcementMode,
    AzurePolicyBaselineEnrollment Enrollment,
    AzurePolicyBaselineEnforcement EffectivePolicy,
    AzurePolicyReportedCompliance ReportedCompliance,
    bool? MatchesBaselineParameters,
    DateTimeOffset? PolicyStateTimestamp);

public enum AzurePolicyBaselineControl
{
    StorageSecureTransfer,
    StorageAnonymousBlobAccess,
    StorageMinimumTls,
    StorageSharedKey,
    KeyVaultPublicNetwork,
    KeyVaultSoftDelete,
    KeyVaultPurgeProtection,
}

public enum AzurePolicyBaselineCompliance { Unknown, Compliant, NonCompliant }
public enum AzurePolicyReportedCompliance { Unknown, Compliant, NonCompliant, Exempt, NotApplicable }
public enum AzurePolicyBaselineEffect { Unknown, Audit, Deny, Disabled }
public enum AzurePolicyBaselineEnforcementMode { Unknown, Default, DoNotEnforce, Enroll }
public enum AzurePolicyBaselineEnrollment { Unknown, Enrolled, NotRequired }
public enum AzurePolicyBaselineEnforcement { Unknown, AuditOnly, Deny, NotEnforced, Exempt, Excluded }
public enum AzurePolicyBaselineDependencyStatus
{
    NotAssessedForControl,
    Unknown,
    OnlyUnaffectedDependenciesObserved,
    PotentialConflict,
    ObservedConflict,
}

public sealed record AzurePolicyBaselineDependencyAssessment(
    AzurePolicyBaselineDependencyStatus Status,
    IReadOnlyList<AzurePolicyBaselineDependencySignal> Signals);

public enum AzurePolicyBaselineDependencySignal
{
    AccountKey,
    ServiceSas,
    AccountSas,
    SasSigningMethodUnknown,
    UserDelegationSas,
    MicrosoftEntra,
    PublicNetworkRequired,
    PrivateEndpoint,
    LegacyTls,
    Tls12OrLater,
    Unknown,
}
