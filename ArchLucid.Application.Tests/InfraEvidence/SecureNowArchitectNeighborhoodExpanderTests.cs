using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecureNowArchitectNeighborhoodExpanderTests
{
    private static readonly Guid StorageRg1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid StorageRg2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ManagedIdentityId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private const string StorageRg1Arm =
        "/subscriptions/sub/resourceGroups/rg1/providers/Microsoft.Storage/storageAccounts/sa1";
    private const string StorageRg2Arm =
        "/subscriptions/sub/resourceGroups/rg2/providers/Microsoft.Storage/storageAccounts/sa2";
    private const string ManagedIdentityArm =
        "/subscriptions/sub/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/worker";

    [Fact]
    public void Expand_unrelated_rg_change_seeds_only_changed_resource()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshot();

        IReadOnlySet<Guid> seeds = SecureNowArchitectNeighborhoodExpander.Expand(
            snapshot,
            [
                new AzureInventoryChangeRecord
                {
                    ChangeId = Guid.NewGuid(),
                    ChangeType = AzureInventoryChangeType.NetworkExposureChanged,
                    CloudResourceId = StorageRg2Id,
                    AzureResourceId = StorageRg2Arm,
                },
            ]);

        seeds.Should().Contain(StorageRg2Id);
        seeds.Should().NotContain(StorageRg1Id);
    }

    private static readonly Guid CognitiveWorkloadId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private const string CognitiveArm =
        "/subscriptions/sub/resourceGroups/rg1/providers/Microsoft.CognitiveServices/accounts/foundry1";

    [Fact]
    public void Expand_ai_workload_change_seeds_workload_and_bound_identity_even_without_seed_change_type()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshotWithCognitiveWorkload();

        IReadOnlySet<Guid> seeds = SecureNowArchitectNeighborhoodExpander.Expand(
            snapshot,
            [
                new AzureInventoryChangeRecord
                {
                    ChangeId = Guid.NewGuid(),
                    ChangeType = AzureInventoryChangeType.ResourceModified,
                    CloudResourceId = CognitiveWorkloadId,
                    AzureResourceId = CognitiveArm,
                },
            ]);

        seeds.Should().Contain(CognitiveWorkloadId);
        seeds.Should().Contain(ManagedIdentityId);
    }

    [Fact]
    public void Expand_seeds_all_ai_workload_bindings_even_when_changes_are_unrelated()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshotWithCognitiveWorkload();

        IReadOnlySet<Guid> seeds = SecureNowArchitectNeighborhoodExpander.Expand(
            snapshot,
            [
                new AzureInventoryChangeRecord
                {
                    ChangeId = Guid.NewGuid(),
                    ChangeType = AzureInventoryChangeType.NetworkExposureChanged,
                    CloudResourceId = StorageRg2Id,
                    AzureResourceId = StorageRg2Arm,
                },
            ]);

        seeds.Should().Contain(CognitiveWorkloadId);
        seeds.Should().Contain(ManagedIdentityId);
        seeds.Should().Contain(StorageRg2Id);
    }

    [Fact]
    public void Expand_rbac_change_on_managed_identity_includes_one_hop_neighbor()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshot();

        IReadOnlySet<Guid> seeds = SecureNowArchitectNeighborhoodExpander.Expand(
            snapshot,
            [
                new AzureInventoryChangeRecord
                {
                    ChangeId = Guid.NewGuid(),
                    ChangeType = AzureInventoryChangeType.PermissionChanged,
                    CloudResourceId = ManagedIdentityId,
                    AzureResourceId = ManagedIdentityArm,
                },
            ]);

        seeds.Should().Contain(ManagedIdentityId);
        seeds.Should().Contain(StorageRg1Id);
    }

    [Fact]
    public void Removed_public_ip_invalidates_prior_hops_and_neighbors_but_not_unrelated_targets()
    {
        const string ip = "/subscriptions/sub/resourceGroups/rg1/providers/Microsoft.Network/publicIPAddresses/example";
        const string ipType = "Microsoft.Network/publicIPAddresses";
        Guid ipId = Guid.NewGuid();
        var target = BuildSnapshot();
        var prior = new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = Guid.NewGuid() },
            Resources = [..target.Resources, new AzureInventoryResourceRecord
            {
                ResourceRowId = Guid.NewGuid(), AzureResourceId = ip, ResourceType = ipType, CloudResourceId = ipId,
            }],
            Relationships = [new AzureInventoryResourceRelationshipReadModel
            {
                FromAzureResourceId = ip, ToAzureResourceId = StorageRg1Arm, RelationshipType = "exposes",
            }],
        };
        var removal = new AzureInventoryChangeRecord
        {
            SnapshotAId = prior.Header.SnapshotId, SnapshotBId = target.Header.SnapshotId, AzureResourceId = ip,
            CloudResourceId = ipId, ChangeType = AzureInventoryChangeType.ResourceRemoved, OldValue = ipType,
        };
        var seeds = new HashSet<Guid>();
        var armIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

        Assert.True(SecureNowArchitectNeighborhoodExpander.IsPublicIpRemoval(removal));
        Assert.True(SecureNowArchitectNeighborhoodExpander.TrySeedRemovedPublicIps(prior, target, [removal], seeds, armIds));
        seeds.Should().BeEquivalentTo(new[] { ipId, StorageRg1Id });
        Assert.True(SecureNowArchitectNeighborhoodFilter.PathTouchesSeeds(
            [new SecurityEvidencePathHopRecord { FromNodeId = ip, ToNodeId = StorageRg1Arm }], seeds, armIds));
        Assert.False(SecureNowArchitectNeighborhoodFilter.PathTouchesSeeds(
            [new SecurityEvidencePathHopRecord { FromNodeId = StorageRg2Arm, ToNodeId = ManagedIdentityArm }], seeds, armIds));
        Assert.False(SecureNowArchitectNeighborhoodExpander.TrySeedRemovedPublicIps(prior, prior, [removal], [], armIds));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Public_ip_removal_withdraws_only_the_dependent_cut_point_recommendation_after_complete_capture(bool incomplete)
    {
        const string ip = "/subscriptions/sub/resourceGroups/rg1/providers/Microsoft.Network/publicIPAddresses/fixture";
        const string ipType = "Microsoft.Network/publicIPAddresses";
        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        DateTime now = DateTime.UtcNow;
        Guid priorId = Guid.NewGuid(), targetId = Guid.NewGuid(), ipId = Guid.NewGuid();
        var rows = BuildSnapshot().Resources;
        AzureInventorySnapshotRecord Header(Guid id, DateTime captured, int warnings) => new()
        {
            SnapshotId = id, CapturedUtc = captured, WarningCount = warnings, CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId, SubscriptionId = "sub",
        };
        var prior = new AzureInventorySnapshotDetailReadModel
        {
            Header = Header(priorId, now.AddMinutes(-5), 0),
            Resources = [..rows, new AzureInventoryResourceRecord
            {
                ResourceRowId = Guid.NewGuid(), AzureResourceId = ip, ResourceType = ipType, CloudResourceId = ipId,
            }],
            Relationships = [new AzureInventoryResourceRelationshipReadModel
            {
                FromAzureResourceId = ip, ToAzureResourceId = StorageRg1Arm, RelationshipType = "exposes",
            }],
        };
        var target = new AzureInventorySnapshotDetailReadModel
        {
            Header = Header(targetId, now.AddMinutes(-1), incomplete ? 1 : 0), Resources = rows,
        };
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(x => x.TryGetSnapshotDetailAsync(It.IsAny<ScopeContext>(), priorId, It.IsAny<CancellationToken>())).ReturnsAsync(prior);
        snapshots.Setup(x => x.TryGetSnapshotDetailAsync(It.IsAny<ScopeContext>(), targetId, It.IsAny<CancellationToken>())).ReturnsAsync(target);
        SecurityEvidencePathWithHops CurrentPath(string source, string destination, Guid cloudId)
        {
            Guid pathId = Guid.NewGuid();
            return new(
                new SecurityEvidencePathRecord
                {
                    PathId = pathId, SnapshotId = priorId, TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                },
                [new SecurityEvidencePathHopRecord
                {
                    PathId = pathId, FromNodeId = source, ToNodeId = destination, TenantId = scope.TenantId,
                    CloudResourceId = cloudId, EdgeType = "exposes",
                }]);
        }
        IReadOnlyList<SecurityEvidencePathWithHops> priorPaths =
            [CurrentPath(ip, StorageRg1Arm, ipId), CurrentPath(StorageRg2Arm, ManagedIdentityArm, StorageRg2Id)];
        IReadOnlyList<SecurityEvidencePathWithHops> carried = [];
        Mock<ISecurityEvidencePathRepository> paths = new();
        paths.Setup(x => x.ListWithHopsBySnapshotAsync(It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectSnapshotScopeKey key, CancellationToken _) => key.SnapshotId == priorId ? priorPaths : carried);
        paths.Setup(x => x.InsertBatchIfNotExistsAsync(It.IsAny<IReadOnlyList<SecurityEvidencePathWithHops>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<SecurityEvidencePathWithHops>, CancellationToken>((writes, _) => carried = writes)
            .ReturnsAsync(Array.Empty<SecurityEvidencePathInsertResult>());

        snapshots.Setup(x => x.ListResourcesBySnapshotIdAsync(It.IsAny<ScopeContext>(), priorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(prior.Resources);
        snapshots.Setup(x => x.ListResourcesBySnapshotIdAsync(It.IsAny<ScopeContext>(), targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target.Resources);

        var rankRows = new Dictionary<Guid, IReadOnlyList<SecurityEvidencePathRankRecord>>();
        Mock<ISecurityEvidencePathRankRepository> ranks = new();
        ranks.Setup(x => x.ReplaceRanksForSnapshotInScopeAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<SecurityEvidencePathRankRecord>>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectScopeKey, Guid, IReadOnlyList<SecurityEvidencePathRankRecord>, CancellationToken>(
                (_, snapshot, records, _) => rankRows[snapshot] = records)
            .Returns(Task.CompletedTask);
        ranks.Setup(x => x.ListBySnapshotAsync(It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectSnapshotScopeKey key, CancellationToken _) => rankRows.GetValueOrDefault(key.SnapshotId) ?? []);
        Mock<ISecurityAssetAssertionResolver> assertions = new();
        assertions.Setup(x => x.GetActiveCrownJewelAssertionIdsAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        var recommendationRows = new Dictionary<Guid, IReadOnlyList<SecurityEvidenceCutPointRecord>>();
        Mock<ISecurityEvidenceCutPointRepository> cutPoints = new();
        cutPoints.Setup(x => x.ReplaceCutPointsForSnapshotInScopeAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<SecurityEvidenceCutPointRecord>>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectScopeKey, Guid, IReadOnlyList<SecurityEvidenceCutPointRecord>, CancellationToken>(
                (_, snapshot, records, _) => recommendationRows[snapshot] = records)
            .Returns(Task.CompletedTask);
        Mock<IRemediationPatternRepository> patterns = new();
        patterns.Setup(x => x.ListApprovedVersionsForTenantAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new RemediationPatternApprovedVersionRecord
            {
                Pattern = new RemediationPatternRecord { PatternKey = "remove-public-ip" },
                Version = new RemediationPatternVersionRecord { MatchResourceType = ipType },
            }]);
        var rankingEngine = new PathRankingEngine(paths.Object, ranks.Object, assertions.Object,
            snapshots.Object, NullLogger<PathRankingEngine>.Instance);
        var cutPointEngine = new CutPointAnalysisEngine(paths.Object, ranks.Object, cutPoints.Object,
            snapshots.Object, patterns.Object, NullLogger<CutPointAnalysisEngine>.Instance);
        async Task RankAndRecommendAsync(Guid snapshot)
        {
            Assert.True((await rankingEngine.RunAsync(scope, snapshot, SecureNowArchitectConstants.SystemActorId)).Succeeded);
            Assert.True((await cutPointEngine.RunAsync(scope, snapshot, SecureNowArchitectConstants.SystemActorId)).Succeeded);
        }
        await RankAndRecommendAsync(priorId);
        var historical = recommendationRows[priorId];
        Assert.Contains(historical, x => x.FromNodeId == ip && x.SuggestedPatternKey == "remove-public-ip");
        paths.Invocations.Clear();
        var successful = new PrivilegePathEngineResult { Succeeded = true };
        Mock<IPrivilegePathEngine> privilege = new();
        privilege.Setup(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
            It.IsAny<SecureNowArchitectEngineRunScope>(), null)).ReturnsAsync(successful);
        Mock<IIntendedReachabilityEngine> reachability = new();
        reachability.Setup(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
            It.IsAny<SecureNowArchitectEngineRunScope>(), null)).ReturnsAsync(successful);
        Mock<ICapabilityToFlowEngine> capability = new();
        capability.Setup(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
            It.IsAny<SecureNowArchitectEngineRunScope>())).ReturnsAsync(successful);
        Mock<IToxicCombinationEngine> toxic = new();
        toxic.Setup(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
            It.IsAny<SecureNowArchitectEngineRunScope>())).ReturnsAsync(successful);
        var sut = new SecureNowArchitectNeighborhoodRunner(snapshots.Object, new SecureNowArchitectPathCarryForwardService(paths.Object),
            privilege.Object, reachability.Object, capability.Object, toxic.Object, Mock.Of<IAuditService>(), NullLogger<SecureNowArchitectNeighborhoodRunner>.Instance);

        var result = await sut.RecomputeNeighborhoodAsync(scope,
            new AzureInventoryDiffSummaryRecord { SnapshotAId = priorId, SnapshotBId = targetId },
            [new AzureInventoryChangeRecord
            {
                SnapshotAId = priorId, SnapshotBId = targetId, ChangeType = AzureInventoryChangeType.ResourceRemoved,
                AzureResourceId = ip, CloudResourceId = ipId, OldValue = ipType,
            }]);
        Assert.Equal(!incomplete, result.Succeeded);
        if (incomplete)
        {
            paths.VerifyNoOtherCalls();
            reachability.VerifyNoOtherCalls();
            Assert.False(recommendationRows.ContainsKey(targetId));
        }
        else
        {
            var retained = Assert.Single(carried);
            Assert.Equal(targetId, retained.Path.SnapshotId);
            Assert.Equal(StorageRg2Arm, Assert.Single(retained.Hops).FromNodeId);
            await RankAndRecommendAsync(targetId);
            Assert.DoesNotContain(recommendationRows[targetId], x => x.SuggestedPatternKey == "remove-public-ip");
            Assert.Contains(recommendationRows[targetId], x => x.FromNodeId == StorageRg2Arm);
            reachability.Verify(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope>(), null), Times.Once);
            capability.Verify(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope>()), Times.Once);
        }
        Assert.Same(historical, recommendationRows[priorId]);
        Assert.Contains(recommendationRows[priorId], x => x.SuggestedPatternKey == "remove-public-ip");
        Assert.Equal(priorId, prior.Header.SnapshotId);
        Assert.Contains(prior.Resources, row => row.AzureResourceId == ip);
    }

    private static AzureInventorySnapshotDetailReadModel BuildSnapshotWithCognitiveWorkload() =>
        new()
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    AzureResourceId = StorageRg1Arm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = StorageRg1Id,
                    ResourceGroup = "rg1",
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    AzureResourceId = StorageRg2Arm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = StorageRg2Id,
                    ResourceGroup = "rg2",
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    AzureResourceId = ManagedIdentityArm,
                    ResourceType = "Microsoft.ManagedIdentity/userAssignedIdentities",
                    CloudResourceId = ManagedIdentityId,
                    ResourceGroup = "rg1",
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    AzureResourceId = CognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = CognitiveWorkloadId,
                    ResourceGroup = "rg1",
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = ManagedIdentityArm,
                    ToAzureResourceId = StorageRg1Arm,
                    RelationshipType = "usesIdentity",
                },
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = CognitiveArm,
                    ToAzureResourceId = ManagedIdentityArm,
                    RelationshipType = "UsesIdentity",
                },
            ],
        };

    private static AzureInventorySnapshotDetailReadModel BuildSnapshot() =>
        new()
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    AzureResourceId = StorageRg1Arm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = StorageRg1Id,
                    ResourceGroup = "rg1",
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    AzureResourceId = StorageRg2Arm,
                    ResourceType = "Microsoft.Storage/storageAccounts",
                    CloudResourceId = StorageRg2Id,
                    ResourceGroup = "rg2",
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    AzureResourceId = ManagedIdentityArm,
                    ResourceType = "Microsoft.ManagedIdentity/userAssignedIdentities",
                    CloudResourceId = ManagedIdentityId,
                    ResourceGroup = "rg1",
                },
            ],
            Relationships =
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = ManagedIdentityArm,
                    ToAzureResourceId = StorageRg1Arm,
                    RelationshipType = "usesIdentity",
                },
            ],
        };
}
