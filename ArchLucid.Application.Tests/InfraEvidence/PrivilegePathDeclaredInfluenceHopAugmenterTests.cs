using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class PrivilegePathDeclaredInfluenceHopAugmenterTests
{
    [Fact]
    public void BuildPersistedHops_prepends_influenced_by_when_binding_matches_ai_workload_path()
    {
        DateTime utcNow = TimeProvider.System.GetUtcNow().UtcDateTime;
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();
        SecurityAssetAssertionRecord assertion = new()
        {
            AssertionId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            TenantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ProjectId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            CloudResourceId = AiAgentExposureSyntheticSnapshots.PinnedAiWorkloadCloudResourceId,
            Status = SecurityAssetAssertionStatus.Active,
            ExpirationUtc = utcNow.AddDays(30),
            EvidenceReference = AiDeclaredInfluenceEvidenceReference.Format("public-web-corpus"),
        };
        IReadOnlyList<AiDeclaredInfluenceBinding> bindings =
            AiDeclaredInfluenceCatalog.ListActive(snapshot, [assertion], utcNow);
        AiDeclaredInfluenceBinding binding = bindings.Should().ContainSingle().Subject;
        string workloadArm = binding.WorkloadAzureResourceId;

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        IReadOnlyList<PrivilegePathCandidate> candidates = PrivilegePathEnumerator
            .EnumerateWithLimits(graph, new PrivilegePathEngineOptions())
            .Candidates;
        PrivilegePathCandidate? candidate = candidates.FirstOrDefault(candidateRow =>
            AiDeclaredInfluenceExposureMatcher.ShouldTagPrivilegePath(candidateRow, snapshot, bindings));

        candidate.Should().NotBeNull();

        IReadOnlyList<PrivilegePathEdge> hops = PrivilegePathDeclaredInfluenceHopAugmenter.BuildPersistedHops(
            candidate!,
            snapshot,
            [binding]);

        hops.Should().NotBeEmpty();
        hops[0].EdgeType.Should().Be(GraphEdgeTypes.InfluencedBy);
        hops[0].ProvenanceKind.Should().Be(ProvenanceKind.HumanAssertion);
        hops[0].FromNodeId.Should().Be(AiDeclaredInfluenceNodeId.Format("public-web-corpus"));
        hops[0].ToNodeId.Should().Be(ArmResourceIdNormalizer.Normalize(workloadArm));
        hops.Count.Should().Be(candidate!.Hops.Count + 1);
    }

    [Fact]
    public void BuildPersistedHops_leaves_hops_unchanged_without_matching_binding()
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();
        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(snapshot);
        PrivilegePathCandidate candidate = PrivilegePathEnumerator
            .EnumerateWithLimits(graph, new PrivilegePathEngineOptions())
            .Candidates
            .First(candidateRow => candidateRow.Hops.Count > 0);

        IReadOnlyList<PrivilegePathEdge> hops = PrivilegePathDeclaredInfluenceHopAugmenter.BuildPersistedHops(
            candidate,
            snapshot,
            []);

        hops.Should().BeSameAs(candidate.Hops);
    }
}