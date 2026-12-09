namespace ArchLucid.Core.AzureExtractor;

/// <summary>Outcome for a forensic ARM resource document row (inventory FND-187).</summary>
public static class AzureInventoryForensicArmResourceDocumentStatuses
{
    public const string Succeeded = "succeeded";

    public const string ReaderGetFailed = "readerGetFailed";

    public const string OmittedPackageSizeCap = "omittedPackageSizeCap";

    public const string SpilledInPackage = "spilledInPackage";

    public const string SpilledToArtifactBlob = "spilledToArtifactBlob";
}