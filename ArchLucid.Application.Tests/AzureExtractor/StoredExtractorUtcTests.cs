using System.Globalization;

using ArchLucid.Application.AzureExtractor;
using ArchLucid.Application.CloudInventoryExtractor;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class StoredExtractorUtcTests
{
    private static readonly DateTime Utc = new(2026, 11, 28, 9, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime Stored = DateTime.SpecifyKind(Utc, DateTimeKind.Unspecified);

    [Theory]
    [InlineData(CloudProvider.Azure)]
    [InlineData(CloudProvider.Aws)]
    [InlineData(CloudProvider.Gcp)]
    public void Provenance_fallback_preserves_stored_created_utc(CloudProvider provider)
    {
        DateTime created = provider == CloudProvider.Azure
            ? AzureExtractorPackageProvenance.FromRecord(new AzureExtractorPackageRecord { CreatedUtc = Stored }).EffectiveCollectionUtc
            : CloudInventoryExtractorPackageProvenance.FromRecord(new CloudInventoryExtractorPackageRecord
            {
                CloudProvider = provider, CreatedUtc = Stored,
            }).EffectiveCollectionUtc;

        Assert.Equal(Utc, created);
        Assert.Equal(DateTimeKind.Utc, created.Kind);
    }

    [Theory]
    [InlineData(CloudProvider.Azure)]
    [InlineData(CloudProvider.Aws)]
    [InlineData(CloudProvider.Gcp)]
    public void Evidence_metadata_and_direct_citations_preserve_offset_free_utc(CloudProvider provider)
    {
        Guid id = Guid.Parse("6d3c4a87-90ba-44cd-a9d5-6b087fd04064");
        EvidenceBundle bundle = new();
        string timestampKey;
        string citationKey;
        string citation;
        if (provider == CloudProvider.Azure)
        {
            AzureExtractorEvidenceBundleMerger.Merge(bundle, new AzureExtractorPackageProvenance
            {
                PackageId = id, SchemaVersion = 1, CollectionTimestampUtc = Stored,
            });
            timestampKey = AzureExtractorEvidenceBundleMerger.MetadataCollectionTimestampUtcKey;
            citationKey = AzureExtractorEvidenceBundleMerger.MetadataCostCitationKey;
            citation = AzureExtractorCitationFormatter.FormatStoredPackageCitation(id, 1, Stored);
        }
        else
        {
            CloudInventoryExtractorEvidenceBundleMerger.Merge(bundle, new CloudInventoryExtractorPackageProvenance
            {
                PackageId = id, CloudProvider = provider, ScopeId = "scope", SchemaVersion = 1,
                CollectionTimestampUtc = Stored,
            });
            timestampKey = CloudInventoryExtractorEvidenceBundleMerger.MetadataCollectionTimestampUtcKey(provider);
            citationKey = CloudInventoryExtractorEvidenceBundleMerger.MetadataCostCitationKey(provider);
            citation = CloudInventoryExtractorCitationFormatter.FormatStoredPackageCitation(id, provider, 1, Stored, "scope");
        }

        string expected = Utc.ToString("O", CultureInfo.InvariantCulture);
        Assert.Equal(expected, bundle.Metadata[timestampKey]);
        Assert.Contains("collectionTimestampUtc=" + expected, citation, StringComparison.Ordinal);
        Assert.Equal(citation, bundle.Metadata[citationKey]);
    }
}
