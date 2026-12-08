namespace ArchLucid.Core.AzureExtractor;

/// <summary>Package byte-size thresholds for hosted Azure extractor collections (FND-192).</summary>
public static class HostedAzureExtractorPackageSizeGuardrails
{
    public const int LargePackageWarningBytes = 48 * 1024 * 1024;
}