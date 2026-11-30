using ArchLucid.ArtifactSynthesis.Mermaid;
using ArchLucid.Contracts.Persistence.Graph;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InventoryDiagramGraphPeelFilterTests
{
    [Fact]
    public void Filter_preserves_provenance_of_the_source_snapshot()
    {
        GraphSnapshot source = new()
        {
            SchemaVersion = 2,
            GraphSnapshotId = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            ContextSnapshotId = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            RunId = Guid.Parse("00000000-0000-0000-0000-000000000003"),
            CreatedUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            Warnings = ["inventory sample incomplete"],
        };

        GraphSnapshot filtered = InventoryDiagramGraphPeelFilter.Filter(
            source,
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Microsoft.Network/networkInterfaces" });

        Assert.NotSame(source, filtered);
        Assert.Equal(source.SchemaVersion, filtered.SchemaVersion);
        Assert.Equal(source.GraphSnapshotId, filtered.GraphSnapshotId);
        Assert.Equal(source.ContextSnapshotId, filtered.ContextSnapshotId);
        Assert.Equal(source.RunId, filtered.RunId);
        Assert.Equal(source.CreatedUtc, filtered.CreatedUtc);
        Assert.Equal(source.Warnings.AsEnumerable(), filtered.Warnings);
    }
}
