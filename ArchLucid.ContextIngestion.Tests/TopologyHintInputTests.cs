using ArchLucid.ContextIngestion.ConnectorStages;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.ContextIngestion.Models.ConnectorPayloads;
using ArchLucid.ContextIngestion.Topology;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TopologyHintInputTests
{
    [Fact]
    public async Task Null_hints_are_ignored_without_losing_valid_hierarchy()
    {
        TopologyHintsPayloadNormalizer normalizer = new(new PolicyTopologyOverlapResolver());

        NormalizedContextBatch batch = await normalizer.NormalizeAsync(
            new TopologyHintsPayload { TopologyHints = [null!, "  Region / Worker  ", "   ", "region/worker"] },
            CancellationToken.None);

        CanonicalObject node = Assert.Single(batch.CanonicalObjects);
        Assert.Equal("region/worker", node.Properties["text"]);
        Assert.Equal(TopologyHintStableObjectIds.FromHintName("Region / Worker"), node.ObjectId);
        Assert.Equal("obj-" + TopologyHintStableObjectIds.FromHintName("region"), node.Properties["parentNodeId"]);
    }
}
