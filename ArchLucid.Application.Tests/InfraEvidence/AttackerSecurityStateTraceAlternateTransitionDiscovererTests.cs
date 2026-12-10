using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AttackerSecurityStateTraceAlternateTransitionDiscovererTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid SnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid WitnessPathId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid SiblingPathId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(TenantId, WorkspaceId, ProjectId);

    [Fact]
    public void ApplyFromSnapshotSearchGraph_adds_sibling_diverging_hop_as_alternate()
    {
        SecurityEvidencePathWithHops witness = BuildPath(
            WitnessPathId,
            sharedFirstHop: true,
            terminalNode: "resource:witness");

        SecurityEvidencePathWithHops sibling = BuildPath(
            SiblingPathId,
            sharedFirstHop: true,
            terminalNode: "resource:sibling");

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceAssembly.Build(
                witness.Path,
                witness.Hops,
                Scope,
                snapshotSearchPaths: [witness, sibling]);

        trace.AlternateTransitions.Should().HaveCount(1);
        trace.AlternateTransitions[0].ToNodeId.Should().Be("resource:sibling");
        trace.AlternateTransitions[0].TransitionId.Should().StartWith($"alt-{SiblingPathId:N}-");
    }

    [Fact]
    public void ApplyFromSnapshotSearchGraph_skips_when_witness_is_only_path()
    {
        SecurityEvidencePathWithHops witness = BuildPath(WitnessPathId, sharedFirstHop: true, terminalNode: "resource:sa");

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceAssembly.Build(
                witness.Path,
                witness.Hops,
                Scope,
                snapshotSearchPaths: [witness]);

        trace.AlternateTransitions.Should().BeEmpty();
    }

    private static SecurityEvidencePathWithHops BuildPath(
        Guid pathId,
        bool sharedFirstHop,
        string terminalNode)
    {
        DateTime utcNow = DateTime.UtcNow;
        List<SecurityEvidencePathHopRecord> hops =
        [
            new()
            {
                HopRowId = Guid.NewGuid(),
                PathId = pathId,
                TenantId = TenantId,
                HopOrdinal = 1,
                FromNodeId = "start",
                ToNodeId = "station",
                EdgeType = "role-assignment",
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Reader",
            },
            new()
            {
                HopRowId = Guid.NewGuid(),
                PathId = pathId,
                TenantId = TenantId,
                HopOrdinal = 2,
                FromNodeId = "station",
                ToNodeId = terminalNode,
                EdgeType = GraphEdgeTypes.CanRead,
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                InferenceSource = GraphEdgeInferenceSources.InventoryRbacDataPlaneMap,
                EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Reader",
            },
        ];

        SecurityEvidencePathRecord header = new()
        {
            PathId = pathId,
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