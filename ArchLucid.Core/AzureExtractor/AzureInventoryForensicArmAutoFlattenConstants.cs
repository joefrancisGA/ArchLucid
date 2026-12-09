namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Per-resource auto-flatten limits from hydrated forensic ARM JSON (inventory FND-188).
/// </summary>
public static class AzureInventoryForensicArmAutoFlattenConstants
{
    public const int MaxAddedPayloadUtf8Bytes = 32 * 1024;

    public const int MaxWalkDepth = 48;

    public const int MaxScalarUtf8Bytes = 8 * 1024;

    public const string PayloadCappedKey = "inventoryForensicAutoFlatten.payloadCapped";

    public const string OverflowEvidenceKey = "inventoryForensicAutoFlatten.overflowEvidence";
}