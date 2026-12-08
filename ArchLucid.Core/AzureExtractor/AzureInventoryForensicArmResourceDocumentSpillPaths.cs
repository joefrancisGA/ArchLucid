using System.Security.Cryptography;
using System.Text;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>ZIP entry paths for inlined forensic ARM JSON spill files (inventory FND-187).</summary>
public static class AzureInventoryForensicArmResourceDocumentSpillPaths
{
    private const string SpillPrefix = "arm-resource-documents/spill/";

    public static string BuildEntryPath(string resourceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceId);

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(resourceId.Trim().ToLowerInvariant()));
        string hex = Convert.ToHexString(hash).ToLowerInvariant();

        return $"{SpillPrefix}{hex}.json";
    }
}