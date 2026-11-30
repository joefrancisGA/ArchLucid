using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Contracts.Persistence.Graph;

namespace ArchLucid.Application.Tests.Runs.Orchestration;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TopologyMergeSnapshotSchemaTests
{
    [Fact]
    public void Merge_preserves_snapshot_schema_version_while_materializing_the_proposal()
    {
        GraphSnapshot graph = new() { GraphSnapshotId = Guid.NewGuid(), SchemaVersion = 2 };
        AgentResult result = new()
        {
            ResultId = "topology-result",
            AgentType = AgentType.Topology,
            ProposedChanges = new AgentTopologyProposal
            {
                SourceAgent = AgentType.Topology,
                AddedServices =
                [
                    new ManifestService
                    {
                        ServiceId = "service-1",
                        ServiceName = "Service",
                        ServiceType = ServiceType.Api,
                        RuntimePlatform = RuntimePlatform.AppService,
                    },
                ],
            },
        };

        GraphSnapshot merged = AgentTopologyProposalGraphMerge.WithMergedTopologyProposals(graph, [result]);

        Assert.NotSame(graph, merged);
        Assert.Equal(graph.GraphSnapshotId, merged.GraphSnapshotId);
        Assert.Equal(graph.SchemaVersion, merged.SchemaVersion);
        Assert.Equal("service-1", Assert.Single(merged.Nodes).NodeId);
        Assert.Empty(graph.Nodes);
    }
}
