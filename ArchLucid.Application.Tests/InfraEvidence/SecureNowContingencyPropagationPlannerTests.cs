using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecureNowContingencyPropagationPlannerTests
{
    private static readonly Guid TenantId = Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1");
    private static readonly Guid SnapshotId = Guid.Parse("b2b2b2b2-b2b2-b2b2-b2b2-b2b2b2b2b2b2");
    private const string SharedIdentityNode =
        "identity:/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/worker";

    [Fact]
    public void Propagate_shared_identity_removes_all_paths()
    {
        Guid path1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid path2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> rankedPaths =
        [
            BuildPath(path1, SharedIdentityNode, "public-ip-a"),
            BuildPath(path2, SharedIdentityNode, "public-ip-b"),
        ];

        SecureNowContingencyPropagationResult result = SecureNowContingencyPropagationPlanner.Propagate(
            rankedPaths,
            [new SecureNowContingencyHypothesis { Kind = SecureNowContingencyKind.ManagedIdentity, NodeIdPattern = "userAssignedIdentities/worker" }]);

        result.InitialPathCount.Should().Be(2);
        result.RemainingPathCount.Should().Be(0);
        result.Steps.Should().ContainSingle();
        result.Steps[0].PathsRemovedCount.Should().Be(2);
    }

    [Fact]
    public void Propagate_depth_two_does_not_create_additional_steps_when_only_one_hypothesis_matches()
    {
        Guid path1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid path2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> rankedPaths =
        [
            BuildPath(path1, SharedIdentityNode, "public-ip-a"),
            BuildPath(path2, "identity:other", "public-ip-b"),
        ];

        SecureNowContingencyPropagationResult result = SecureNowContingencyPropagationPlanner.Propagate(
            rankedPaths,
            [
                new SecureNowContingencyHypothesis
                {
                    Kind = SecureNowContingencyKind.ManagedIdentity,
                    NodeIdPattern = "userAssignedIdentities/worker",
                    Depth = 2,
                },
            ]);

        result.Steps.Should().ContainSingle();
        result.RemainingPathCount.Should().Be(1);
    }

    private static (SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops) BuildPath(
        Guid pathId,
        string identityNode,
        string publicIpNode)
    {
        SecurityEvidencePathRecord header = new()
        {
            PathId = pathId,
            TenantId = TenantId,
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            SnapshotId = SnapshotId,
            PathKind = PathKind.Privilege,
            PathConfidenceBand = PathConfidenceBand.Confirmed,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
        [
            new SecurityEvidencePathHopRecord
            {
                HopRowId = Guid.NewGuid(),
                PathId = pathId,
                TenantId = TenantId,
                HopOrdinal = 1,
                FromNodeId = identityNode,
                ToNodeId = publicIpNode,
                EdgeType = GraphEdgeTypes.UsesIdentity,
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                EvidenceReference = $"test:{pathId:N}",
            },
            new SecurityEvidencePathHopRecord
            {
                HopRowId = Guid.NewGuid(),
                PathId = pathId,
                TenantId = TenantId,
                HopOrdinal = 2,
                FromNodeId = publicIpNode,
                ToNodeId = SecureNowArchitectConstants.InternetPublicExposureNodeId,
                EdgeType = SecureNowArchitectConstants.PublicNetworkAccessHopEdgeType,
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                EvidenceReference = $"test-public:{pathId:N}",
            },
        ];

        SecurityEvidencePathGuard.ValidatedPath validated =
            SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

        return (validated.Path, validated.Hops.ToList());
    }
}