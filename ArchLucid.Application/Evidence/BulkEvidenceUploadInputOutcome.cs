namespace ArchLucid.Application.Evidence;

/// <summary>Catalog-confirmed evidence written for one multipart input. A ZIP may produce multiple items.</summary>
public sealed record BulkEvidenceUploadInputOutcome(
    int FileIndex,
    string Status,
    IReadOnlyList<BulkEvidenceUploadStoredItem> EvidenceItems)
{
    public const string Uploaded = "uploaded";
    public const string Partial = "partial";
    public const string Failed = "failed";
    public const string Skipped = "skipped";
    public const string NotAttempted = "notAttempted";
}

public sealed record BulkEvidenceUploadStoredItem(string EvidenceItemId, string FileName);
