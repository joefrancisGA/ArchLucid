using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Persistence.HistoricalRevalidation;

namespace ArchLucid.Persistence.Tests.HistoricalRevalidation;

[Trait("Category", "Unit")]
public sealed class InMemoryHistoricalProductDefectStoreSnapshotTests
{
    private static readonly string OriginalDigest = new('a', 64);
    private static readonly DateTimeOffset At = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Draft_owns_a_snapshot_of_caller_version_and_digest_lists()
    {
        InMemoryHistoricalProductDefectStore store = new();
        List<string> versions = ["1.0"];
        List<string> digests = [OriginalDigest];
        HistoricalProductDefectRecord draft = Draft(versions, digests);

        Assert.Equal(HistoricalProductDefectWriteOutcome.Created,
            await store.CreateDraftAsync(draft, CancellationToken.None));
        versions.Add("2.0");
        digests.Clear();

        HistoricalProductDefectRecord? stored = await store.ReadAsync(draft.DefectId, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal("1.0", Assert.Single(stored.AffectedVersions));
        Assert.Equal(OriginalDigest, Assert.Single(stored.AffectedSha256Digests));
    }

    [Fact]
    public async Task Confirmed_collections_do_not_expose_mutable_backing_lists()
    {
        InMemoryHistoricalProductDefectStore store = new();
        HistoricalProductDefectRecord draft = Draft(new List<string> { "1.0" }, new List<string> { OriginalDigest });
        HistoricalProductDefectImageBinding image = new("ArchLucid", "Recorded", "sha256:" + OriginalDigest,
            "2.0", "runtime", "dependencies", "config", "output", "canonical");
        Assert.Equal(HistoricalProductDefectWriteOutcome.Created,
            await store.CreateDraftAsync(draft, CancellationToken.None));
        Assert.Equal(HistoricalProductDefectWriteOutcome.Updated,
            await store.AddImageAsync(draft.DefectId, image, CancellationToken.None));
        Assert.Equal(HistoricalProductDefectWriteOutcome.Confirmed,
            await store.ConfirmAsync(draft.DefectId, "operator", At, CancellationToken.None));

        HistoricalProductDefectRecord? stored = await store.ReadAsync(draft.DefectId, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal(HistoricalProductDefectStatus.Confirmed, stored.Status);
        Assert.False(stored.AffectedVersions is IList<string> { IsReadOnly: false });
        Assert.False(stored.AffectedSha256Digests is IList<string> { IsReadOnly: false });
        Assert.IsNotType<HistoricalProductDefectImageBinding[]>(stored.Images);
        Assert.Equal(image, Assert.Single(stored.Images));
    }

    private static HistoricalProductDefectRecord Draft(IReadOnlyList<string> versions, IReadOnlyList<string> digests) =>
        new(Guid.NewGuid(), HistoricalProductDefectStatus.Draft, HistoricalLineage.ComponentKind.Component,
            "component", versions, digests, HistoricalCampaign.Severity.Medium, "2.0",
            OriginalDigest, "operator", At, null, null, []);
}
