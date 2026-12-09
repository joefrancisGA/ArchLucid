using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Payload custodians merge into signed reviewed portfolio capture (FND-143).</summary>
public sealed class SystemicRemediationReviewedCaptureAttachment
{
    [Required]
    public string RunId
    {
        get;
        set;
    } = string.Empty;

    public string? RecommendedOptionId
    {
        get;
        set;
    }

    public Guid? InventorySnapshotId
    {
        get;
        set;
    }

    /// <summary>SHA-256 hex over canonical attachment fields (not independent approval).</summary>
    [Required]
    public string AttachmentDigestSha256
    {
        get;
        set;
    } = string.Empty;
}