namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     One redacted whole-resource ARM JSON document in the extractor package (inventory FND-187).
/// </summary>
public sealed class AzureInventoryForensicArmResourceDocumentRow
{
    public required string ResourceId { get; init; }

    public required string ResourceType { get; init; }

    public required string CaptureSource { get; init; }

    public required string Status { get; init; }

    public string? ApiVersion { get; init; }

    /// <summary>Redacted ARM JSON when <see cref="Status"/> is <see cref="AzureInventoryForensicArmResourceDocumentStatuses.Succeeded"/>.</summary>
    public string? DocumentJson { get; init; }

    public string? WarningCode { get; init; }
}