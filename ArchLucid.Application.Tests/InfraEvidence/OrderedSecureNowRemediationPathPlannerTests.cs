using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class OrderedSecureNowRemediationPathPlannerTests
{
    private static readonly Guid TenantId = Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1");
    private static readonly Guid SnapshotId = Guid.Parse("b2b2b2b2-b2b2-b2b2-b2b2-b2b2b2b2b2b2");
    private static readonly Guid Path1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Path2 = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Path3 = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private const string SharedIdentityNode =
        "identity:/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/worker";

    [Fact]
    public void Plan_three_shared_identity_paths_collapses_all_in_one_step()
    {
        List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> rankedPaths =
        [
            BuildPath(Path1, BuildIdentityHop(Path1, SharedIdentityNode, "public-ip-1")),
            BuildPath(Path2, BuildIdentityHop(Path2, SharedIdentityNode, "public-ip-2")),
            BuildPath(Path3, BuildIdentityHop(Path3, SharedIdentityNode, "public-ip-3")),
        ];

        OrderedSecureNowRemediationPlan plan = OrderedSecureNowRemediationPathPlanner.Plan(
            rankedPaths,
            new Dictionary<Guid, string?>());

        plan.RuleVersion.Should().Be(SecurityEvidenceCutPointConstants.RuleVersion);
        plan.InitialPathCount.Should().Be(3);
        plan.FinalRemainingPathCount.Should().Be(0);
        plan.Steps.Should().ContainSingle();
        plan.Steps[0].PathsCollapsedCount.Should().Be(3);
        plan.Steps[0].CollapsedPathIds.Should().BeEquivalentTo(new[] { Path1, Path2, Path3 });
        plan.Steps[0].SimulationDisclaimer.Should().Contain("not applied");
    }

    [Fact]
    public void Plan_is_deterministic_for_the_same_snapshot()
    {
        List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> rankedPaths =
        [
            BuildPath(Path1, BuildIdentityHop(Path1, SharedIdentityNode, "public-ip-1")),
            BuildPath(Path2, BuildIdentityHop(Path2, SharedIdentityNode, "public-ip-2")),
        ];

        OrderedSecureNowRemediationPlan first = OrderedSecureNowRemediationPathPlanner.Plan(
            rankedPaths,
            new Dictionary<Guid, string?>());
        OrderedSecureNowRemediationPlan second = OrderedSecureNowRemediationPathPlanner.Plan(
            rankedPaths,
            new Dictionary<Guid, string?>());

        second.Should().BeEquivalentTo(first);
    }

    [Fact]
    public void Plan_respects_max_steps_and_stop_threshold()
    {
        List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> rankedPaths =
        [
            BuildPath(Path1, BuildIdentityHop(Path1, SharedIdentityNode, "public-ip-1")),
            BuildPath(Path2, BuildIdentityHop(Path2, "identity:other", "public-ip-2")),
        ];

        OrderedSecureNowRemediationPathOptions options = new()
        {
            MaxSteps = 0,
            StopWhenRemainingPathsAtOrBelow = 1,
        };

        OrderedSecureNowRemediationPlan plan = OrderedSecureNowRemediationPathPlanner.Plan(
            rankedPaths,
            new Dictionary<Guid, string?>(),
            options);

        plan.Steps.Should().BeEmpty();
        plan.FinalRemainingPathCount.Should().Be(2);
    }

    private static (SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops) BuildPath(
        Guid pathId,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops)
    {
        DateTime utcNow = DateTime.UtcNow;
        SecurityEvidencePathRecord header = new()
        {
            PathId = pathId,
            TenantId = TenantId,
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            SnapshotId = SnapshotId,
            PathKind = PathKind.Privilege,
            PathConfidenceBand = PathConfidenceBand.Confirmed,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        SecurityEvidencePathGuard.ValidatedPath validated =
            SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

        return (validated.Path, validated.Hops.ToList());
    }

    private static IReadOnlyList<SecurityEvidencePathHopRecord> BuildIdentityHop(
        Guid pathId,
        string identityNodeId,
        string publicIpNodeId) =>
    [
        new SecurityEvidencePathHopRecord
        {
            HopRowId = Guid.NewGuid(),
            PathId = pathId,
            TenantId = TenantId,
            HopOrdinal = 1,
            FromNodeId = identityNodeId,
            ToNodeId = publicIpNodeId,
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
            FromNodeId = publicIpNodeId,
            ToNodeId = SecureNowArchitectConstants.InternetPublicExposureNodeId,
            EdgeType = SecureNowArchitectConstants.PublicNetworkAccessHopEdgeType,
            ProvenanceKind = ProvenanceKind.ObservedFact,
            HopConfidenceBand = PathConfidenceBand.Confirmed,
            EvidenceReference = $"test-public:{pathId:N}",
        },
    ];
}