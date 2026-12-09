using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public static class SystemicRemediationReviewedCaptureAttachmentValidator
{
    public static bool TryValidate(
        string runId,
        SystemicRemediationReviewedCaptureAttachment attachment,
        SystemicRootCauseRemediationAdvisoryResponse advisory,
        out string? failureReason)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        ArgumentNullException.ThrowIfNull(advisory);
        failureReason = null;

        if (!string.Equals(runId, attachment.RunId, StringComparison.Ordinal))
        {
            failureReason = "run_id_mismatch";
            return false;
        }

        string expectedDigest = SystemicRemediationReviewedCaptureAttachmentBuilder.ComputeDigest(attachment);

        if (!string.Equals(expectedDigest, attachment.AttachmentDigestSha256, StringComparison.OrdinalIgnoreCase))
        {
            failureReason = "attachment_digest_invalid";
            return false;
        }

        SystemicRemediationReviewedCaptureAttachment canonical =
            SystemicRemediationReviewedCaptureAttachmentBuilder.Build(runId, advisory);

        if (!string.Equals(canonical.AttachmentDigestSha256, attachment.AttachmentDigestSha256, StringComparison.OrdinalIgnoreCase))
        {
            failureReason = "attachment_stale_vs_current_advisory";
            return false;
        }

        return true;
    }
}