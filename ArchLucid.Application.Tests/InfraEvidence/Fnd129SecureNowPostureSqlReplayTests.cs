using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.AzureExtractor;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Serialization;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Application")]
[Trait("Category", "Integration")]
[Trait("Category", "SqlServerContainer")]
public sealed class Fnd129SecureNowPostureSqlReplayTests
{
    private const string ConnectionVariable = "ARCHLUCID_FND129_REHEARSAL_SQL";

    [SkippableFact]
    public async Task Sealed_captures_reconcile_lost_and_late_journal_deliveries_without_rewriting_SQL_history()
    {
        string? configured = Environment.GetEnvironmentVariable(ConnectionVariable);
        Skip.If(string.IsNullOrWhiteSpace(configured), "This proof requires its dedicated disposable SQL runner.");
        var admin = new SqlConnectionStringBuilder(configured);
        Assert.Equal("127.0.0.1,1433", admin.DataSource);
        Assert.Equal("master", admin.InitialCatalog);
        Assert.Empty(admin.AttachDBFilename);
        admin.Pooling = false;
        var owned = new SqlConnectionStringBuilder(admin.ConnectionString)
        {
            InitialCatalog = "ArchLucidFnd129Test_" + Guid.NewGuid().ToString("N"),
        };

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        CancellationToken ct = timeout.Token;
        await using (var connection = new SqlConnection(admin.ConnectionString))
        {
            await connection.OpenAsync(ct);
            const string sql = "DECLARE @sql nvarchar(256) = N'CREATE DATABASE ' + QUOTENAME(@name); EXEC sys.sp_executesql @sql;";
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@name", owned.InitialCatalog);
            await command.ExecuteNonQueryAsync(ct);
        }
        try
        {
            // DatabaseMigrator.Run(...) is synchronous and does not accept a CancellationToken.
            // Run it on a separate task and bound the wait by the same timeout used elsewhere in the test.
            await Task.Run(
                    () => DatabaseMigrator.Run(owned.ConnectionString),
                    CancellationToken.None)
                .WaitAsync(ct);

            var db = new SqlConnectionFactory(owned.ConnectionString);
            await ReplayAsync(db, ct);
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(owned.ConnectionString);
        }
    }

    private static async Task ReplayAsync(SqlConnectionFactory db, CancellationToken ct)
    {
        var subscription = Guid.NewGuid();
        var project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var scope = new ScopeContext { TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId };
        var active = Mock.Of<IScopeContextProvider>(s => s.GetCurrentScope() == scope);
        // SQL records a real adoption time. Anchor the synthetic calendar around that clock,
        // then vary only capture time using the fake clock. No backdating of the SQL binding.
        DateTime start = TimeProvider.System.GetUtcNow().UtcDateTime.Date.AddDays(-1);
        start = DateTime.SpecifyKind(start, DateTimeKind.Utc);
        var clock = new FakeTimeProvider(new DateTimeOffset(start, TimeSpan.Zero));
        var assets = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var snapshots = new SqlAzureInventorySnapshotRepository(db);
        var diffs = new SqlAzureInventoryDiffRepository(db);
        var journal = new InventoryChangeJournal(snapshots, diffs, active);
        var ledger = new SqlPostureObservationLedger(db, active);
        var trend = new SecureNowPostureTrend(ledger, active);
        var paths = new Mock<ISecurityEvidencePathRepository>(MockBehavior.Strict);
        var search = new Mock<ISecurityEvidencePathSearchCoverageRepository>(MockBehavior.Strict);
        var checkpoints = new Mock<IAnalysisRecoveryRepository>(MockBehavior.Strict);
        var jobs = new Mock<ISecureNowAnalysisRecoveryJobs>(MockBehavior.Strict);
        var blobs = new Mock<IArtifactBlobStore>(MockBehavior.Strict);
        var inputs = new SecureNowDependencyInputs(new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshots, paths.Object, search.Object, Mock.Of<ISecurityAssetAssertionResolver>(),
            Mock.Of<ISecurityEvidencePathRankRepository>(), Mock.Of<IRemediationPatternRepository>(), checkpoints.Object,
            Mock.Of<IArchitectureDiagramReconciliationRepository>(), clock);
        var capture = new SecureNowPostureCapture(inputs, jobs.Object, snapshots,
            new(blobs.Object, NullLogger<SecureNowResourceCoverageArtifact>.Instance), ledger, active, clock,
            NullLogger<SecureNowPostureCapture>.Instance);

        // The independent checkpoint expectations are counts of distinct intended-exposure assets.
        // The supplied witnesses are synthetic. Recovery receipt generation and validation are production code.
        var baseline = await SeedAsync(0, 0);
        var late = await SeedAsync(30, 1);
        var material = await SeedAsync(60, 2);
        var recovery = await SeedAsync(90, 0);
        Guid delayedDelivery = await DiffAsync(baseline.Id, late.Id);
        Guid materialDelivery = await DiffAsync(late.Id, material.Id);
        Guid designation = Guid.NewGuid();
        await new SqlAzureInventoryBaselineRepository(db).InsertAsync(new AzureInventoryBaselineRecord
        {
            BaselineId = designation, TenantId = project.TenantId, WorkspaceId = project.WorkspaceId,
            ProjectId = project.ProjectId, SnapshotId = baseline.Id, BaselineKind = AzureInventoryBaselineKind.Security,
            SubscriptionId = subscription.ToString("D"), DesignatedBy = "synthetic-operator", DesignatedUtc = start,
        }, ct);
        Assert.Equal(WriteResult.Recorded, await capture.CaptureAsync(baseline.Id, ct));
        var first = Assert.Single(await ledger.ListAsync(project, subscription, start, start.AddDays(1), 10, ct));
        Assert.Equal(baseline.ReceiptDigest, first.EvidenceSha256);
        Assert.Equal(WriteResult.Recorded, await ledger.AcceptAsync(project, designation, baseline.Id, subscription, first.ProjectionSha256, ct));
        var accepted = Assert.IsType<Accepted>(await ledger.ReadAcceptanceAsync(project, subscription, designation, ct));
        Assert.Equal(baseline.Id, accepted.Observation.CaptureId);
        await AssertTrendAsync(0, baseline.Id, 0, accepted.AcceptedUtc);

        var delivery = await DeliverAsync(materialDelivery, WriteResult.Recorded);
        await AssertTrendAsync(60, material.Id, 2);
        var duplicate = await DeliverAsync(materialDelivery, WriteResult.Duplicate);
        Assert.Equal(delivery.Changes, duplicate.Changes);
        await DeliverAsync(delayedDelivery, WriteResult.Recorded);
        await AssertTrendAsync(30, late.Id, 1);
        await AssertTrendAsync(90, material.Id, 2);

        // Explicit test reconciliation from the trusted snapshot, not evidence inferred from silence.
        Assert.Equal(WriteResult.Recorded, await capture.CaptureAsync(recovery.Id, ct));
        await AssertTrendAsync(90, recovery.Id, 0);
        await DeliverAsync(materialDelivery, WriteResult.Duplicate);
        await AssertTrendAsync(90, recovery.Id, 0);

        var history = await ledger.ListAsync(project, subscription, start, start.AddDays(90), 10, ct);
        Assert.Equal(new[] { recovery.ReceiptDigest, material.ReceiptDigest, late.ReceiptDigest, baseline.ReceiptDigest },
            history.Select(row => row.EvidenceSha256));
        var atMaterial = Assert.Single(history, row => row.CaptureId == material.Id);
        Assert.Equal(2, atMaterial.Exposures.Length);
        Assert.Contains(atMaterial.Exposures, asset => asset.AssetId == assets[0] && asset.PathIds.Length == 2);
        Assert.Single(history.Select(row => row.ProjectionSha256).Distinct(StringComparer.Ordinal));

        async Task AssertTrendAsync(int day, Guid captureId, int expected, DateTime? asOf = null)
        {
            var result = await trend.ReadAsync(subscription, designation, asOf ?? start.AddDays(day),
                TimeSpan.FromDays(60), TimeSpan.FromDays(40), ct);
            Assert.Equal(SecureNowPostureTrend.Status.Known, result.State);
            Assert.Equal(captureId, result.LatestCapture);
            Assert.Equal(expected, result.ExposureCount);
            Assert.Equal(expected, result.BaselineDelta);
        }

        async Task<InventoryChangeJournalPage> DeliverAsync(Guid diff, WriteResult expected)
        {
            var result = Assert.IsType<InventoryChangeJournalPage>(await journal.ReadAsync(project, diff, 1, 10, ct));
            Assert.Equal(InventoryChangeOrder.Ordered, result.Order);
            Assert.True(result.BothCapturesComplete);
            Assert.False(result.EstablishesEffectiveState);
            Assert.Single(result.Changes);
            Assert.Equal(expected, await capture.CaptureAsync(result.Scope.SnapshotId, ct));
            return result;
        }

        async Task<Guid> DiffAsync(Guid before, Guid after)
        {
            Guid id = Guid.NewGuid();
            var persisted = await diffs.InsertDiffAsync(scope, new()
            {
                DiffId = id, SnapshotAId = before, SnapshotBId = after, SubscriptionId = subscription.ToString("D"),
                Summary = new() { DiffId = id, SnapshotAId = before, SnapshotBId = after, TotalChanges = 1, ResourceModifiedCount = 1 },
                Changes = [new()
                {
                    ChangeId = Guid.NewGuid(), DiffId = id, SnapshotAId = before, SnapshotBId = after,
                    ChangeType = AzureInventoryChangeType.ResourceModified, ProvenanceKind = ProvenanceKind.ObservedFact,
                }],
            }, ct);
            return persisted.DiffId;
        }

        async Task<(Guid Id, string ReceiptDigest)> SeedAsync(int day, int exposed)
        {
            DateTime time = DateTime.SpecifyKind(start.AddDays(day), System.DateTimeKind.Utc);
            clock.SetUtcNow(new DateTimeOffset(time, System.TimeSpan.Zero));
            Guid package = Guid.NewGuid();
            Guid snapshot = Guid.NewGuid();
            await new SqlAzureExtractorPackageRepository(db).InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = package, TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId,
                CreatedUtc = time, SchemaVersion = 1, OriginalFileName = "synthetic-inventory.zip", ManifestJson = "{}", PackageBytes = [0x50, 0x4B],
            }, ct);
            await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshot, TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId,
                PackageId = package, SubscriptionId = subscription.ToString("D"), CapturedUtc = time, CaptureVersion = "synthetic-v1",
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CreatedUtc = time, UpdatedUtc = time,
            }, ct);
            var inventory = assets.Select((asset, index) => new AzureInventoryResourceRecord
            {
                ResourceRowId = Guid.NewGuid(), SnapshotId = snapshot, TenantId = project.TenantId, CloudResourceId = asset,
                AzureResourceId = $"/subscriptions/{subscription:D}/resourceGroups/synthetic/providers/Microsoft.Storage/storageAccounts/fixture{index}",
                ResourceType = "Microsoft.Storage/storageAccounts",
            }).ToArray();
            await snapshots.MaterializeSnapshotAsync(scope, snapshot, new()
            {
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CompletenessScore = 1m,
                ContentHashSha256 = Enumerable.Repeat((byte)day, 32).ToArray(),
                CollectorVersion = "synthetic-collector-v1", CaptureMethod = AzureInventoryCaptureMethod.HostedReader,
                ResourceCount = inventory.Length, Resources = inventory,
            }, ct);
            var key = ProjectSnapshotScopeKey.Create(project, snapshot);
            var rows = inventory.Take(exposed).Select(resource => CreateReachabilityPath(resource.AzureResourceId)).ToList();

            if (exposed == 2)
                rows.Add(CreateReachabilityPath(inventory[0].AzureResourceId)); // Two supports for one asset.
            paths.Setup(p => p.ListWithHopsBySnapshotAsync(key, ct)).ReturnsAsync(rows);
            search.Setup(s => s.ListBySnapshotAsync(It.Is<ScopeContext>(c => project.Matches(c.TenantId, c.WorkspaceId, c.ProjectId)),
                snapshot, ct)).ReturnsAsync([]);

            var header = Assert.IsType<AzureInventorySnapshotRecord>(await snapshots.TryGetBySnapshotIdAsync(scope, snapshot, ct));
            string version = new('A', 64);
            var receipt = await inputs.CreateReceiptAsync(scope, header, version, 24, true, ct);
            Assert.NotNull(receipt);
            var detail = new ResourceAnalysisCoverageDetail(ResourceAnalysisCoverageProjection.Schema, AnalysisCoverageStates.Complete,
                snapshot, new Dictionary<string, int>(), 0, []);
            string blob = JsonSerializer.Serialize(detail, AuditJsonSerializationOptions.Instance);
            string digest = AnalysisDependencyFingerprint.Digest(blob);
            receipt = receipt with
            {
                SettingsSha256 = new string('B', 64), AlgorithmSetVersion = new string('C', 64),
                ResourceAnalysisCoverageIncomplete = false, ResourceAnalysisCoverageDigest = digest,
            };
            checkpoints.Setup(repo => repo.ReadAsync(new(project, "securenow", snapshot, "job"), ct))
                .ReturnsAsync(new AnalysisRecoveryClaim { State = "succeeded", InputVersion = version, ResultReference = JsonSerializer.Serialize(receipt) });
            jobs.Setup(repo => repo.TryGetAsync(project, snapshot, ct)).ReturnsAsync(new SecureNowAnalysisRecoveryJob
            {
                TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId,
                SnapshotId = snapshot, InputVersion = version, Outcome = "succeeded",
            });
            string blobKey = $"analysis-coverage/{project.TenantId:N}/{project.WorkspaceId:N}/{project.ProjectId:N}/{snapshot:N}/{digest}.json";
            blobs.Setup(b => b.TryGetExistingUriAsync("artifact-contents", blobKey, ct)).ReturnsAsync(blobKey);
            blobs.Setup(b => b.ReadAsync(blobKey, ct)).ReturnsAsync(blob);
            return (snapshot, AnalysisDependencyFingerprint.Digest(receipt));

            SecurityEvidencePathWithHops CreateReachabilityPath(string terminal)
            {
                Guid id = Guid.NewGuid();
                return new(new()
                {
                    PathId = id, TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId,
                    SnapshotId = snapshot, PathKind = PathKind.IntendedReachability, PathConfidenceBand = PathConfidenceBand.HighlyLikely,
                }, [new() { PathId = id, TenantId = project.TenantId, HopOrdinal = 1, ToNodeId = terminal, HopConfidenceBand = PathConfidenceBand.HighlyLikely }]);
            }
        }
    }
}
