using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Application.ArchitectureIntelligence;

/// <summary>Maps validation pipeline output to honest sponsor-facing evidence tiers (TB-2340 item 46).</summary>
internal static class EvidenceSupportTierResolver
{
    // Eligibility for further review. Semantic support alone is not independent factual verification.
    internal static HashSet<string> SupportedFindingIds(IReadOnlyList<EvidenceValidationResult> results) =>
        results.GroupBy(result => result.FindingId, StringComparer.Ordinal)
            .Where(group => group.All(IsSupported))
            .Select(group => group.Key)
            .ToHashSet(StringComparer.Ordinal);

    private static bool IsSupported(EvidenceValidationResult result) =>
        result.SemanticVerificationDeferredReason is null && (result.StorageSharedKeyAccess is { } sharedKey
            ? sharedKey.Outcome == StorageSharedKeyVerificationOutcome.Verified
            : result.StorageMinimumTls is { } tls
                ? tls.Outcome == StorageMinimumTlsOutcome.Verified
                : result.PublicNetworkAccess is { } observation
                    ? observation.Outcome == PublicNetworkAccessVerificationOutcome.Verified
                    : result.OverallPassedIntegrity && result.SemanticAssessment == SemanticSupportAssessment.Supports);

    internal static EvidenceSupportTier Resolve(EvidenceValidationResult validation)
    {
        ArgumentNullException.ThrowIfNull(validation);

        if (validation.SemanticVerificationDeferredReason is not null)
            return EvidenceSupportTier.Unverified;

        if (validation.StorageSharedKeyAccess is { } sharedKey)
            return sharedKey.Outcome == StorageSharedKeyVerificationOutcome.Verified
                ? EvidenceSupportTier.IntegrityVerified : EvidenceSupportTier.Unverified;

        if (validation.StorageMinimumTls is { } tls)
            return tls.Outcome == StorageMinimumTlsOutcome.Verified
                ? EvidenceSupportTier.IntegrityVerified : EvidenceSupportTier.Unverified;

        if (validation.PublicNetworkAccess?.Outcome == PublicNetworkAccessVerificationOutcome.Verified)
            return EvidenceSupportTier.IntegrityVerified;

        if (validation.OverallPassedIntegrity && validation.SemanticAssessment == SemanticSupportAssessment.Supports)
            return EvidenceSupportTier.IntegrityVerified;

        if (validation.SemanticAssessment is SemanticSupportAssessment.Supports or SemanticSupportAssessment.PartiallySupports)
            return EvidenceSupportTier.SemanticInferenceFromPartialEvidence;

        return EvidenceSupportTier.Unverified;
    }

    internal static void ApplyToFinding(SpecialistReviewFinding finding, EvidenceValidationResult validation)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(validation);

        EvidenceSupportTier tier = Resolve(validation);
        finding.EvidenceSupportTier = tier;

        if (validation.StorageSharedKeyAccess?.Outcome == StorageSharedKeyVerificationOutcome.Contradicted ||
            validation.StorageMinimumTls?.Outcome == StorageMinimumTlsOutcome.Contradicted ||
            validation.PublicNetworkAccess?.Outcome == PublicNetworkAccessVerificationOutcome.Contradicted)
        {
            finding.EvidenceCondition = EvidenceCondition.Conflicting;
            return;
        }

        if (tier == EvidenceSupportTier.IntegrityVerified)
        {
            finding.EvidenceCondition = EvidenceCondition.Sufficient;
            return;
        }

        if (tier == EvidenceSupportTier.SemanticInferenceFromPartialEvidence)
        {
            finding.EvidenceCondition = EvidenceCondition.Unverified;
            return;
        }

        finding.EvidenceCondition = EvidenceCondition.Insufficient;
    }
}
