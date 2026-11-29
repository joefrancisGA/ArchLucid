using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.AuditEvidence;

public static class AuditManualEvidenceFreshnessClassifier
{
    public static AuditEvidenceFreshnessStatus Classify(DateTime? expirationUtc, DateTime referenceUtc)
    {
        if (expirationUtc is null)
            return AuditEvidenceFreshnessStatus.Unknown;

        if (AuditEvidenceFreshnessClassifier.NormalizeUtcTimestamp(referenceUtc)
            >= AuditEvidenceFreshnessClassifier.NormalizeUtcTimestamp(expirationUtc.Value))
            return AuditEvidenceFreshnessStatus.Expired;

        return AuditEvidenceFreshnessStatus.Current;
    }

    public static bool IsValidForCurrentAssessment(
        AuditManualEvidenceSubmissionRecord submission,
        DateTime referenceUtc)
    {
        ArgumentNullException.ThrowIfNull(submission);

        if (submission.ReviewStatus == AuditEvidenceReviewStatus.Rejected)
            return false;

        AuditEvidenceFreshnessStatus freshness = Classify(submission.ExpirationUtc, referenceUtc);

        return !AuditEvidenceFreshnessGate.BlocksCurrentAssessment(freshness);
    }
}
