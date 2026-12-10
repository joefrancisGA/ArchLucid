using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AttackerSecurityStateTraceInventoryGraphAlternateDiscovererTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid PathId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid SnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(TenantId, WorkspaceId, ProjectId);

    [Fact]
    public void Apply_adds_read_write_sibling_on_same_resource_as_alternate()
    {
        SecurityEvidencePathWithHops witness = BuildWitnessPath(GraphEdgeTypes.CanRead);
        InventoryPrivilegePathGraphSnapshot graph = BuildGraphWithReadWriteSiblings();

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceAssembly.Build(
                witness.Path,
                witness.Hops,
                Scope,
                inventoryPrivilegeGraph: graph);

        trace.AlternateTransitions.Should().HaveCount(1);
        trace.AlternateTransitions[0].TransitionId.Should().StartWith("graph-alt-");
        trace.AlternateTransitions[0].ToNodeId.Should().Be("resource:sa");
        trace.AlternateTransitions[0].FromNodeId.Should().Be("station");
        trace.Transitions.Should().HaveCount(2);
    }

    private static InventoryPrivilegePathGraphSnapshot BuildGraphWithReadWriteSiblings() =>
        new()
        {
            OutgoingEdges = new Dictionary<string, List<PrivilegePathEdge>>(StringComparer.OrdinalIgnoreCase)
            {
                ["station"] =
                [
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = "resource:sa",
                        EdgeType = GraphEdgeTypes.CanRead,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                    },
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = "resource:sa",
                        EdgeType = GraphEdgeTypes.CanWrite,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                    },
                ],
            },
        };

    private static SecurityEvidencePathWithHops BuildWitnessPath(string dataPlaneEdge)
    {
        DateTime utcNow = DateTime.UtcNow;
        List<SecurityEvidencePathHopRecord> hops =
        [
            new()
            {
                HopRowId = Guid.NewGuid(),
                PathId = PathId,
                TenantId = TenantId,
                HopOrdinal = 1,
                FromNodeId = "start",
                ToNodeId = "station",
                EdgeType = "role-assignment",
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Contributor",
            },
            new()
            {
                HopRowId = Guid.NewGuid(),
                PathId = PathId,
                TenantId = TenantId,
                HopOrdinal = 2,
                FromNodeId = "station",
                ToNodeId = "resource:sa",
                EdgeType = dataPlaneEdge,
                ProvenanceKind = ProvenanceKind.DerivedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                InferenceSource = GraphEdgeInferenceSources.InventoryRbacDataPlaneMap,
                EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Contributor",
            },
        ];

        SecurityEvidencePathRecord header = new()
        {
            PathId = PathId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            SnapshotId = SnapshotId,
            PathKind = PathKind.Privilege,
            PathConfidenceBand = PathConfidenceBand.Confirmed,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        SecurityEvidencePathGuard.ValidatedPath validated =
            SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

        return new SecurityEvidencePathWithHops(validated.Path, validated.Hops.ToList());
    }
}