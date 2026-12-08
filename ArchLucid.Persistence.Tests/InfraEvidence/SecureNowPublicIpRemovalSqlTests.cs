using System.Security.Cryptography;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
public sealed class SecureNowPublicIpRemovalSqlTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableTheory]
    [InlineData(false, false, AzureInventoryCaptureStatus.Succeeded)]
    [InlineData(true, false, AzureInventoryCaptureStatus.Succeeded)]
    [InlineData(true, true, AzureInventoryCaptureStatus.Succeeded)]
    [InlineData(true, true, AzureInventoryCaptureStatus.Partial)]
    public async Task Public_ip_removal_only_updates_new_recommendations_when_captures_are_complete(
        bool incomplete, bool fullRecompute, AzureInventoryCaptureStatus targetStatus)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var project = ProjectScopeKey.From(scope);
        Guid prior = Guid.NewGuid(), target = Guid.NewGuid();
        var priorKey = ProjectSnapshotScopeKey.Create(project, prior);
        var targetKey = ProjectSnapshotScopeKey.Create(project, target);
        string subscription = Guid.NewGuid().ToString("D");
        string prefix = $"/subscriptions/{subscription}/resourceGroups/rg/providers";
        string ip = $"{prefix}/Microsoft.Network/publicIPAddresses/former-address";
        string attached = $"{prefix}/Microsoft.Network/networkInterfaces/former-attachment";
        string unrelated = $"{prefix}/Microsoft.Storage/storageAccounts/unrelated";
        const string ipType = "Microsoft.Network/publicIPAddresses";
        Guid ipId = Guid.NewGuid(), attachedId = Guid.NewGuid(), unrelatedId = Guid.NewGuid();
        DateTime now = DateTime.UtcNow;

        var factory = new SqlConnectionFactory(fixture.ConnectionString);
        var packages = new SqlAzureExtractorPackageRepository(factory);
        var snapshots = new SqlAzureInventorySnapshotRepository(factory);
        var diffRows = new SqlAzureInventoryDiffRepository(factory);
        var paths = new SqlSecurityEvidencePathRepository(factory);
        var ranks = new SqlSecurityEvidencePathRankRepository(factory);
        var cuts = new SqlSecurityEvidenceCutPointRepository(factory);

        await AddCaptureAsync(prior, now.AddMinutes(-2), includeAddress: true, warnings: 0, AzureInventoryCaptureStatus.Succeeded);
        await AddCaptureAsync(target, now.AddMinutes(-1), includeAddress: false, warnings: incomplete ? 1 : 0, targetStatus);
        (await paths.InsertBatchIfNotExistsAsync([Path(ip, attached, ipId), Path(unrelated, "other-node", unrelatedId)]))
            .Should().OnlyContain(write => write.Created);

        var patterns = new Mock<IRemediationPatternRepository>(MockBehavior.Strict);
        patterns.Setup(x => x.ListApprovedVersionsForTenantAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new RemediationPatternApprovedVersionRecord
            {
                Pattern = new RemediationPatternRecord { PatternKey = "remove-public-ip" },
                Version = new RemediationPatternVersionRecord { MatchResourceType = ipType },
            }]);
        var assertions = new Mock<ISecurityAssetAssertionResolver>(MockBehavior.Strict);
        assertions.Setup(x => x.GetActiveCrownJewelAssertionIdsAsync(project, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        var ranking = new PathRankingEngine(paths, ranks, assertions.Object, snapshots, NullLogger<PathRankingEngine>.Instance);
        var cutPoint = new CutPointAnalysisEngine(paths, ranks, cuts, snapshots, patterns.Object, NullLogger<CutPointAnalysisEngine>.Instance);
        const string actor = SecureNowArchitectConstants.SystemActorId;
        (await ranking.RunAsync(scope, prior, actor)).Succeeded.Should().BeTrue();
        (await cutPoint.RunAsync(scope, prior, actor)).Succeeded.Should().BeTrue();
        var originalCuts = await cuts.ListBySnapshotAsync(priorKey);
        originalCuts.Should().Contain(row => row.FromNodeId == ip && row.SuggestedPatternKey == "remove-public-ip");
        var originalPaths = await paths.ListWithHopsBySnapshotAsync(priorKey);
        var originalCapture = await snapshots.TryGetBySnapshotIdAsync(scope, prior);

        var privilege = new Mock<IPrivilegePathEngine>(MockBehavior.Strict);
        var reach = new Mock<IIntendedReachabilityEngine>(MockBehavior.Strict);
        var toxic = new Mock<IToxicCombinationEngine>(MockBehavior.Strict);
        var drift = new Mock<IFourRealityDriftEngine>(MockBehavior.Strict);
        var successful = new PrivilegePathEngineResult { Succeeded = true };
        if (!incomplete)
        {
            privilege.Setup(x => x.RunAsync(scope, target, actor, It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope>(), null)).ReturnsAsync(successful);
            reach.Setup(x => x.RunAsync(scope, target, actor, It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope>(), null)).ReturnsAsync(successful);
            toxic.Setup(x => x.RunAsync(scope, target, actor, It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope>())).ReturnsAsync(successful);
            drift.Setup(x => x.RunAsync(scope, target, actor, It.IsAny<CancellationToken>())).ReturnsAsync(successful);
        }
        var audit = new Mock<IAuditService>();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        Mock<ICapabilityToFlowEngine> capability = new();
        if (!incomplete)
        {
            capability.Setup(x => x.RunAsync(scope, target, actor, It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope>())).ReturnsAsync(successful);
        }

        var neighborhood = new SecureNowArchitectNeighborhoodRunner(snapshots, new SecureNowArchitectPathCarryForwardService(paths),
            privilege.Object, reach.Object, capability.Object, toxic.Object, audit.Object, NullLogger<SecureNowArchitectNeighborhoodRunner>.Instance);
        var options = Microsoft.Extensions.Options.Options.Create(new SecureNowArchitectNeighborhoodOptions { FullRecompute = fullRecompute });
        var scopes = Mock.Of<IScopeContextProvider>(provider => provider.GetCurrentScope() == scope);
        var diff = new AzureInventoryDiffService(snapshots, diffRows,
            [new SecureNowArchitectDiffConsumer(scopes, options, neighborhood)], NullLogger<AzureInventoryDiffService>.Instance);
        var coordinator = new AzureInventorySnapshotPostMaterializeCoordinator(
            snapshots, diff, options, neighborhood, privilege.Object, reach.Object, toxic.Object,
            new Mock<ICapabilityToFlowEngine>(MockBehavior.Strict).Object,
            new Mock<ISharedControlBlastRadiusEngine>(MockBehavior.Strict).Object,
            drift.Object, ranking, cutPoint,
            new SecurityEvidencePathRoutingSyncService(snapshots, paths, new SqlSecurityEvidencePathRoutingRepository(factory)));

        if (incomplete)
        {
            var error = await Assert.ThrowsAnyAsync<InvalidOperationException>(
                () => coordinator.OnSnapshotMaterializedAsync(scope, target, subscription));
            Assert.Contains("securenow.public_ip_removal_evidence", error.Message, StringComparison.Ordinal);
            Assert.Null(await diffRows.TryGetBySnapshotPairAsync(scope, prior, target));
            (await paths.ListWithHopsBySnapshotAsync(targetKey)).Should().BeEmpty();
            (await ranks.ListBySnapshotAsync(targetKey)).Should().BeEmpty();
            (await cuts.ListBySnapshotAsync(targetKey)).Should().BeEmpty();
        }
        else
        {
            await coordinator.OnSnapshotMaterializedAsync(scope, target, subscription);
            var savedDiff = await diffRows.TryGetBySnapshotPairAsync(scope, prior, target);
            Assert.NotNull(savedDiff);
            (await diffRows.ListChangesByDiffIdAsync(scope, savedDiff.DiffId)).Should().Contain(
                change => change.ChangeType == AzureInventoryChangeType.ResourceRemoved && change.AzureResourceId == ip);
            var retained = (await paths.ListWithHopsBySnapshotAsync(targetKey)).Should().ContainSingle().Which;
            retained.Hops.Should().ContainSingle().Which.FromNodeId.Should().Be(unrelated);
            (await ranks.ListBySnapshotAsync(targetKey)).Should().ContainSingle();
            var targetCuts = await cuts.ListBySnapshotAsync(targetKey);
            targetCuts.Should().Contain(row => row.FromNodeId == unrelated);
            targetCuts.Should().NotContain(row => row.SuggestedPatternKey == "remove-public-ip");
        }

        (await cuts.ListBySnapshotAsync(priorKey)).Should().BeEquivalentTo(originalCuts);
        (await paths.ListWithHopsBySnapshotAsync(priorKey)).Should().BeEquivalentTo(originalPaths);
        (await snapshots.TryGetBySnapshotIdAsync(scope, prior))!.ContentHashSha256.Should().Equal(originalCapture!.ContentHashSha256!);

        async Task AddCaptureAsync(Guid snapshot, DateTime captured, bool includeAddress, int warnings, AzureInventoryCaptureStatus status)
        {
            Guid package = Guid.NewGuid();
            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = package, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                CreatedUtc = captured, SchemaVersion = 2, OriginalFileName = "synthetic.zip", ManifestJson = "{}", PackageBytes = [0x50, 0x4B],
            });
            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshot, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                PackageId = package, SubscriptionId = subscription, CaptureStatus = AzureInventoryCaptureStatus.Pending,
                CreatedUtc = captured, UpdatedUtc = captured, CapturedUtc = captured,
            });
            List<AzureInventoryResourceRecord> resources =
            [
                Resource(attached, "Microsoft.Network/networkInterfaces", attachedId),
                Resource(unrelated, "Microsoft.Storage/storageAccounts", unrelatedId),
            ];
            if (includeAddress)
                resources.Add(Resource(ip, ipType, ipId));
            await snapshots.MaterializeSnapshotAsync(scope, snapshot, new AzureInventorySnapshotMaterializeWriteRequest
            {
                CaptureStatus = status, Resources = resources, ResourceCount = resources.Count,
                ContentHashSha256 = SHA256.HashData(snapshot.ToByteArray()), WarningCount = warnings,
                RelationshipCount = includeAddress ? 1 : 0,
                Relationships = includeAddress
                    ? [new() { FromAzureResourceId = ip, ToAzureResourceId = attached, RelationshipType = "exposes" }]
                    : [],
            });

            AzureInventoryResourceRecord Resource(string armId, string type, Guid cloudId) => new()
            {
                ResourceRowId = Guid.NewGuid(), SnapshotId = snapshot, TenantId = scope.TenantId, AzureResourceId = armId,
                ResourceType = type, CloudResourceId = cloudId, ResourceGroup = "rg", SubscriptionId = subscription, Region = "eastus",
            };
        }

        SecurityEvidencePathWithHops Path(string from, string to, Guid cloudId)
        {
            Guid id = Guid.NewGuid();
            return new(new SecurityEvidencePathRecord
            {
                PathId = id, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                SnapshotId = prior, PathKind = PathKind.Privilege, PathConfidenceBand = PathConfidenceBand.Confirmed,
                CreatedUtc = now, UpdatedUtc = now,
            }, [new SecurityEvidencePathHopRecord
            {
                HopRowId = Guid.NewGuid(), HopOrdinal = 1, PathId = id, TenantId = scope.TenantId, CloudResourceId = cloudId,
                FromNodeId = from, ToNodeId = to, EdgeType = "exposes", ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed, EvidenceReference = $"snapshot:{prior:D}",
            }]);
        }
    }
}
