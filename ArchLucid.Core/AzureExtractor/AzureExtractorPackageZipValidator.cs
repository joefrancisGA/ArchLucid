namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Validates customer Azure extractor ZIP layout and supported manifest schemas.
///     Reads relevant JSON entries in place without extracting files from the archive.
/// </summary>
public static partial class AzureExtractorPackageZipValidator
{
    public const string ManifestEntryName = AzureExtractorPackageZipEntryNames.Manifest;

    public const string ResourcesEntryName = AzureExtractorPackageZipEntryNames.Resources;

    public const int SupportedSchemaVersion = AzureExtractorZipSchema.CurrentVersion;

    public const int MinimumSupportedSchemaVersion = AzureExtractorZipSchema.MinimumSupportedVersion;
}
