using System.Text.Json;

using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;

namespace ArchLucid.Decisioning.Services;

/// <summary>
///     Gates which findings may enter authority snapshot merge and rollups.
/// </summary>
public static class AuthorityFindingAuthorityGate
{
    public const string SpecialistReviewFindingType = "ArchitectureIntelligence.SpecialistReview";
    public const string InventoryVerificationProperty = "architectureIntelligence.independentInventoryVerification";
    public const string StorageTlsVerificationProperty = "architectureIntelligence.independentStorageTlsVerification";
    public const string StorageSharedKeyVerificationProperty = "architectureIntelligence.independentStorageSharedKeyVerification";

    private const string HypothesisFindingType = "ArchitectureIntelligence.AdversarialChallenge";
    private const string HypothesisPolicyRuleId = "architecture-intelligence.adversarial.hypothesis";
    private const string AdversarialLanePropertyKey = "architectureIntelligence.adversarialLane";

    public static bool IsExcludedFromAuthoritySnapshotMerge(Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        if (string.Equals(finding.FindingType, HypothesisFindingType, StringComparison.Ordinal))
            return true;

        if (string.Equals(finding.PolicyRuleId, HypothesisPolicyRuleId, StringComparison.OrdinalIgnoreCase))
            return true;

        if (finding.Properties is not null
            && finding.Properties.TryGetValue(AdversarialLanePropertyKey, out string? lane)
            && string.Equals(lane, AdversarialLane.AdversarialChallenge.ToString(), StringComparison.Ordinal))
            return true;

        if (IsAgentResultFinding(finding))
            return finding.Classification != FindingClassification.DecisionGradeFinding ||
                ReadAgentInventoryReceipt(finding) is null;

        return RequiresIndependentVerification(finding) && !HasIndependentVerificationReceipt(finding);
    }

    public static bool RequiresIndependentVerification(Finding finding) =>
        string.Equals(finding.FindingType, SpecialistReviewFindingType, StringComparison.OrdinalIgnoreCase);

    public static bool IsAgentResultFinding(Finding finding) =>
        InsightDensityFindingSourceClassifier.IsAgentArchitectureFinding(finding.FindingType) &&
        !InsightDensityFindingSourceClassifier.IsInsightGeneratorFinding(finding.FindingType);

    public static AgentInventoryFindingReceipt? ReadAgentInventoryReceipt(Finding finding)
    {
        if (finding.Properties is null ||
            !finding.Properties.TryGetValue(AgentInventoryFindingReceipt.PropertyKey, out string? json) ||
            ReadReceipt<AgentInventoryFindingReceipt>(json) is not { } receipt ||
            !receipt.Matches(receipt.Claim, finding.Title) ||
            !string.Equals(finding.Rationale, receipt.Claim.VerifiedStatement, StringComparison.Ordinal) ||
            finding.EnforcementTier != FindingEnforcementTier.Advisory)
            return null;

        return receipt;
    }

    // The scoped publisher issues these receipts only after rereading the actual evidence. The merge
    // boundary only checks the saved format. It cannot independently attest a binding or reread it.
    private static bool HasIndependentVerificationReceipt(Finding finding)
    {
        if (finding.Properties is not { } properties)
            return false;

        bool hasNetwork = properties.TryGetValue(InventoryVerificationProperty, out string? network);
        bool hasTls = properties.TryGetValue(StorageTlsVerificationProperty, out string? tls);
        bool hasSharedKey = properties.TryGetValue(StorageSharedKeyVerificationProperty, out string? sharedKey);
        if ((hasNetwork ? 1 : 0) + (hasTls ? 1 : 0) + (hasSharedKey ? 1 : 0) != 1)
            return false;

        if (hasNetwork)
        {
            return ReadReceipt<PublicNetworkAccessVerification>(network) is
                {
                    Outcome: PublicNetworkAccessVerificationOutcome.Verified, CapturedUtc: not null,
                    Evidence: { VerifierVersion: "azure-inventory-public-network-access/1", MaximumCaptureAgeHours: 24 } evidence
                } observation &&
                (string.Equals(evidence.PropertyKey, "publicNetworkAccess", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(evidence.PropertyKey, "properties.publicNetworkAccess", StringComparison.OrdinalIgnoreCase)) &&
                HasIdentity(observation.CloudResourceId, observation.SnapshotId, evidence.ResourceRowId,
                    evidence.TenantId, evidence.WorkspaceId, evidence.ProjectId);
        }

        if (hasTls)
        {
            return ReadReceipt<StorageMinimumTlsVerification>(tls) is
                {
                    Outcome: StorageMinimumTlsOutcome.Verified, CapturedUtc: not null,
                    Version: StorageMinimumTlsVerification.VerifierVersion,
                    ObservedVersion: StorageMinimumTlsVerification.ExpectedVersion,
                } observation &&
                HasIdentity(observation.CloudResourceId, observation.SnapshotId, observation.ResourceRowId,
                    observation.TenantId, observation.WorkspaceId, observation.ProjectId);
        }

        return ReadReceipt<StorageSharedKeyVerification>(sharedKey) is
            { Outcome: StorageSharedKeyVerificationOutcome.Verified } receipt && receipt.HasBoundEvidence();
    }

    private static bool HasIdentity(Guid resource, Guid? snapshot, Guid? row, Guid? tenant, Guid? workspace, Guid? project) =>
        resource != Guid.Empty && IsBound(snapshot) && IsBound(row) &&
        IsBound(tenant) && IsBound(workspace) && IsBound(project);

    private static bool IsBound(Guid? id) => id is Guid value && value != Guid.Empty;

    private static T? ReadReceipt<T>(string? json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static List<Finding> ForAuthoritySnapshotMerge(IReadOnlyList<Finding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        return findings.Where(finding => !IsExcludedFromAuthoritySnapshotMerge(finding)).ToList();
    }
}
