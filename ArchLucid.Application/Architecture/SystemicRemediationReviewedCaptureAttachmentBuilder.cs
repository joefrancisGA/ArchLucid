using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public static class SystemicRemediationReviewedCaptureAttachmentBuilder
{
    private static readonly JsonSerializerOptions CanonicalJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static SystemicRemediationReviewedCaptureAttachment Build(
        string runId,
        SystemicRootCauseRemediationAdvisoryResponse advisory)
    {
        ArgumentNullException.ThrowIfNull(advisory);

        SystemicRemediationReviewedCaptureAttachment attachment = new()
        {
            RunId = runId,
            RecommendedOptionId = advisory.RecommendedOptionId,
            InventorySnapshotId = advisory.PortfolioProposalBinding?.InventorySnapshotId,
        };

        attachment.AttachmentDigestSha256 = ComputeDigest(attachment);

        return attachment;
    }

    public static string ComputeDigest(SystemicRemediationReviewedCaptureAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);

        var payload = new
        {
            runId = attachment.RunId,
            recommendedOptionId = attachment.RecommendedOptionId,
            inventorySnapshotId = attachment.InventorySnapshotId,
        };

        byte[] utf8 = JsonSerializer.SerializeToUtf8Bytes(payload, CanonicalJson);

        return Convert.ToHexStringLower(SHA256.HashData(utf8));
    }
}