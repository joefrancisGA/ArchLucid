using ArchLucid.Core.InfraEvidence;

using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SqlAuditEvidenceSnapshotRepositoryUtcMappingTests
{
    [Fact]
    public void MapItem_restores_utc_kind_without_shifting_sql_datetime2_collection_time()
    {
        DateTime collected = new(2026, 9, 4, 17, 45, 21, DateTimeKind.Unspecified);
        AuditEvidenceSnapshotItemRecord mapped = SqlAuditEvidenceSnapshotRepository.MapItem(new()
        {
            CollectedUtc = collected,
            CollectionStatus = (int)AuditEvidenceCollectionStatus.Collected,
            FreshnessStatus = (int)AuditEvidenceFreshnessStatus.Current,
            ProvenanceKind = (int)ProvenanceKind.ObservedFact,
        });

        Assert.Equal(collected.Ticks, mapped.CollectedUtc.Ticks);
        Assert.Equal(DateTimeKind.Utc, mapped.CollectedUtc.Kind);
    }
}
