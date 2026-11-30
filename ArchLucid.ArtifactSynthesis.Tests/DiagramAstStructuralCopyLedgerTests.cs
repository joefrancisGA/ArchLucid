using ArchLucid.ArtifactSynthesis.Models;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DiagramAstStructuralCopyLedgerTests
{
    [Fact]
    public void Clone_preserves_ledger_contents_without_sharing_mutable_rows()
    {
        DiagramMermaidLedgerDrop sourceRow = new()
        {
            FromNodeId = "storage",
            ToNodeId = "database",
            Reason = "outside selected scope",
        };
        DiagramAst source = new() { Title = "Inventory", LedgerDrops = [sourceRow] };

        DiagramMermaidLedgerDrop clonedRow = Assert.Single(DiagramAstStructuralCopy.Clone(source).LedgerDrops);
        Assert.Equal(sourceRow.FromNodeId, clonedRow.FromNodeId);
        Assert.Equal(sourceRow.ToNodeId, clonedRow.ToNodeId);
        Assert.Equal(sourceRow.Reason, clonedRow.Reason);

        clonedRow.Reason = "changed in copy";
        Assert.Equal("outside selected scope", sourceRow.Reason);
    }
}
