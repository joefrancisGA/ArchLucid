using System.Security.Cryptography;
using System.Text;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Artifact blob container and content-addressed keys for forensic ARM JSON (inventory FND-187).</summary>
public static class AzureExtractorForensicArmDocumentBlobKeys
{
    public const string ContainerName = "azure-extractor-forensic-arm";

    public static string BuildLogicalBlobName(string resourceId, string redactedDocumentJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(redactedDocumentJson);

        byte[] resourceHash = SHA256.HashData(Encoding.UTF8.GetBytes(resourceId.Trim().ToLowerInvariant()));
        byte[] contentHash = SHA256.HashData(Encoding.UTF8.GetBytes(redactedDocumentJson));

        string resourceHex = Convert.ToHexString(resourceHash).ToLowerInvariant();
        string contentHex = Convert.ToHexString(contentHash).ToLowerInvariant();

        return $"{resourceHex}/{contentHex}.json";
    }
}