using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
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
    public async Task Neighborhood_recomputes_removed_ip_dependents_only_after_complete_capture(bool incomplete)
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
        SecurityEvidencePathWithHops CurrentPath(string source, string destination) => new(
            new SecurityEvidencePathRecord { SnapshotId = priorId },
            [new SecurityEvidencePathHopRecord { FromNodeId = source, ToNodeId = destination, TenantId = scope.TenantId }]);
        Mock<ISecurityEvidencePathRepository> paths = new();
        paths.Setup(x => x.ListWithHopsBySnapshotAsync(It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([CurrentPath(ip, StorageRg1Arm), CurrentPath(StorageRg2Arm, ManagedIdentityArm)]);
        IReadOnlyList<SecurityEvidencePathWithHops> carried = [];
        paths.Setup(x => x.InsertBatchIfNotExistsAsync(It.IsAny<IReadOnlyList<SecurityEvidencePathWithHops>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<SecurityEvidencePathWithHops>, CancellationToken>((writes, _) => carried = writes)
            .ReturnsAsync(Array.Empty<SecurityEvidencePathInsertResult>());
        var successful = new PrivilegePathEngineResult { Succeeded = true };
        Mock<IPrivilegePathEngine> privilege = new();
        privilege.Setup(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
            It.IsAny<SecureNowArchitectEngineRunScope>(), null)).ReturnsAsync(successful);
        Mock<IIntendedReachabilityEngine> reachability = new();
        reachability.Setup(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
            It.IsAny<SecureNowArchitectEngineRunScope>(), null)).ReturnsAsync(successful);
        Mock<IToxicCombinationEngine> toxic = new();
        toxic.Setup(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
            It.IsAny<SecureNowArchitectEngineRunScope>())).ReturnsAsync(successful);
        var sut = new SecureNowArchitectNeighborhoodRunner(snapshots.Object, new SecureNowArchitectPathCarryForwardService(paths.Object),
            privilege.Object, reachability.Object, toxic.Object, Mock.Of<IAuditService>(), NullLogger<SecureNowArchitectNeighborhoodRunner>.Instance);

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
        }
        else
        {
            var retained = Assert.Single(carried);
            Assert.Equal(targetId, retained.Path.SnapshotId);
            Assert.Equal(StorageRg2Arm, Assert.Single(retained.Hops).FromNodeId);
            reachability.Verify(x => x.RunAsync(scope, targetId, It.IsAny<string>(), It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope>(), null), Times.Once);
        }
        Assert.Equal(priorId, prior.Header.SnapshotId);
        Assert.Contains(prior.Resources, row => row.AzureResourceId == ip);
    }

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
