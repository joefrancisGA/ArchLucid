using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Persistence;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Persistence.Findings;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class FindingSemanticSupportBandOverlayWriterTests
{
    private const string Claim = "The garden office opens every Thursday";
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task PersistSnapshotOverlaysAsync_round_trips_boundary_aware_version_and_distinct_hashes()
    {
        var repository = new InMemoryFindingSemanticSupportBandOverlayRepository();
        var writer = new FindingSemanticSupportBandOverlayWriter(repository);
        Guid snapshotId = Guid.NewGuid();
        Finding whole = CreateFinding("whole", ["The garden office\nopens every Thursday"]);
        Finding split = CreateFinding("split", ["The garden office", "opens every Thursday"]);
        FindingSemanticSupportBandEmissionApplicator.Apply([whole]);

        await writer.PersistSnapshotOverlaysAsync(snapshotId, Scope, [whole, split]);

        var persisted = await repository.GetBySnapshotAsync(snapshotId, Scope);
        FindingSemanticSupportBandOverlayRecord wholeOverlay = persisted[whole.FindingId];
        FindingSemanticSupportBandOverlayRecord splitOverlay = persisted[split.FindingId];
        Assert.Equal("as057-v2", wholeOverlay.ScorerVersion);
        Assert.Equal(wholeOverlay.ScorerVersion, splitOverlay.ScorerVersion);
        Assert.Equal(wholeOverlay.ScorerVersion, whole.SemanticSupportBandScorerVersion);
        Assert.Equal(splitOverlay.ScorerVersion, split.SemanticSupportBandScorerVersion);
        Assert.Equal(FindingSemanticSupportBand.Supported, wholeOverlay.Band);
        Assert.Equal(FindingSemanticSupportBand.Unchecked, splitOverlay.Band);
        Assert.Matches("^[0-9a-f]{64}$", Assert.IsType<string>(wholeOverlay.EvidenceExcerptHashSha256));
        Assert.Matches("^[0-9a-f]{64}$", Assert.IsType<string>(splitOverlay.EvidenceExcerptHashSha256));
        Assert.NotEqual(wholeOverlay.EvidenceExcerptHashSha256, splitOverlay.EvidenceExcerptHashSha256);
        Assert.Equal(Claim, whole.Rationale);
        Assert.Equal(Claim, split.Rationale);
    }

    [Fact]
    public async Task PersistAssignedOverlaysAsync_retains_historical_version_and_hash_without_rescoring()
    {
        var repository = new InMemoryFindingSemanticSupportBandOverlayRepository();
        var writer = new FindingSemanticSupportBandOverlayWriter(repository);
        Guid snapshotId = Guid.NewGuid();
        Finding legacy = CreateFinding("legacy", ["The garden office", "opens every Thursday"]);
        legacy.SemanticSupportBand = FindingSemanticSupportBand.Supported;

        await writer.PersistAssignedOverlaysAsync(snapshotId, Scope, [legacy], "as057-v1");

        var persisted = await repository.GetBySnapshotAsync(snapshotId, Scope);
        FindingSemanticSupportBandOverlayRecord overlay = Assert.Single(persisted).Value;
        Assert.Equal("as057-v1", overlay.ScorerVersion);
        Assert.Equal(FindingSemanticSupportBand.Supported, overlay.Band);
        Assert.Equal("965d3ee8fe2844826fe4eeafd59eb4188aba0e3389cc4c27d24f56dc5e8112e7", overlay.EvidenceExcerptHashSha256);
        Assert.Equal(overlay.ScorerVersion, legacy.SemanticSupportBandScorerVersion);
    }

    private static Finding CreateFinding(string id, List<string> excerpts) => new()
    {
        FindingId = id,
        Title = "Opening hours",
        Rationale = Claim,
        EvidenceRefs = excerpts,
    };
}
