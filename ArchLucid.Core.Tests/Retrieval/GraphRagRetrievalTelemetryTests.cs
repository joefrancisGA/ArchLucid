using ArchLucid.Core.Retrieval;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Retrieval;

[Trait("Category", "Unit")]
public sealed class GraphRagRetrievalTelemetryTests
{
    [Theory]
    [InlineData(0.49, 0.49, false)]
    [InlineData(0.50, 0.49, true)]
    [InlineData(0.50, 0.50, false)]
    [InlineData(0.75, 0.75, false)]
    public void ShouldApplyPilotFloorWarn_uses_inclusive_neighbor_and_exclusive_citation_thresholds(
        double neighborShare, double citationCoverage, bool warn)
    {
        GraphRagRetrievalTelemetry.ShouldApplyPilotFloorWarn(neighborShare, citationCoverage)
            .Should().Be(warn);
    }

    [Fact]
    public void CountFromHits_counts_seed_and_neighbor_source_types()
    {
        IReadOnlyList<RetrievalHit> hits =
        [
            new RetrievalHit { SourceType = GraphRagRetrievalTelemetry.SeedSourceType, ChunkId = "a" },
            new RetrievalHit { SourceType = GraphRagRetrievalTelemetry.NeighborSourceType, ChunkId = "b" },
            new RetrievalHit { SourceType = GraphRagRetrievalTelemetry.NeighborSourceType, ChunkId = "c" },
        ];

        GraphRagHitCounts counts = GraphRagRetrievalTelemetry.CountFromHits(hits);

        counts.SeedHits.Should().Be(1);
        counts.NeighborsAdded.Should().Be(2);
    }
}
