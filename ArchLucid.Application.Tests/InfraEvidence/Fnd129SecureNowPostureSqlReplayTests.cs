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
    public Task Sealed_captures_reconcile_lost_and_late_journal_deliveries_without_rewriting_SQL_history() =>
        WithDisposableCatalogAsync((db, ct) => ReplayAsync(db, disruptedFixture: false, ct));

    [SkippableFact]
    public Task Disrupted_fixture_preserves_scoped_receipts_and_matches_all_five_SQL_checkpoints() =>
        WithDisposableCatalogAsync((db, ct) => ReplayAsync(db, disruptedFixture: true, ct));

    private static async Task WithDisposableCatalogAsync(Func<SqlConnectionFactory, CancellationToken, Task> replay)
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
            await replay(db, ct);
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(owned.ConnectionString);
        }
    }

    private static async Task ReplayAsync(SqlConnectionFactory db, bool disruptedFixture, CancellationToken ct)
    {
        var subscription = Guid.NewGuid();
        var project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var scope = new ScopeContext { TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId };
        var active = Mock.Of<IScopeContextProvider>(s => s.GetCurrentScope() == scope);
        // SQL stamps adoption with its real clock. In the daily fixture, place that
        // adoption between the day-0 capture and the first day-1 trend read.
        DateTime utcNow = TimeProvider.System.GetUtcNow().UtcDateTime;
        // The inventory write can round SQL datetime parameters, but the ledger
        // read uses a datetime2 lower bound. Keep synthetic instants exact in both.
        DateTime wholeSecondUtc = utcNow.AddTicks(-(utcNow.Ticks % TimeSpan.TicksPerSecond));
        DateTime start = disruptedFixture ? wholeSecondUtc.AddHours(-12) : utcNow.Date.AddDays(-1);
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

        Guid designation = Guid.NewGuid();
        var fixtureAssets = new Dictionary<string, Guid>(StringComparer.Ordinal)
        {
            ["edge"] = Guid.NewGuid(), ["route"] = Guid.NewGuid(),
            ["service"] = assets[0], ["unrelated"] = Guid.NewGuid(),
        };
        if (disruptedFixture)
        {
            await ReplayDisruptedFixtureAsync();
            return;
        }

        // The independent checkpoint expectations are counts of distinct intended-exposure assets.
        // The supplied witnesses are synthetic. Recovery receipt generation and validation are production code.
        var baseline = await SeedAsync(0, 0);
        var late = await SeedAsync(30, 1);
        var material = await SeedAsync(60, 2);
        var recovery = await SeedAsync(90, 0);
        Guid delayedDelivery = await DiffAsync(baseline.Id, late.Id);
        Guid materialDelivery = await DiffAsync(late.Id, material.Id);
        var accepted = await BindBaselineAsync(baseline);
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


        async Task ReplayDisruptedFixtureAsync()
        {
            var world = await Fnd129SecureNowPostureReplayTests.ReadDisruptedWorldAsync(ct);
            var exposure = Assert.Single(world.GetProperty("exposures").EnumerateArray());
            var path = Assert.Single(exposure.GetProperty("paths").EnumerateArray());
            string[] prerequisites = path.EnumerateArray().Select(fact => Assert.IsType<string>(fact.GetString())).ToArray();
            Assert.Equal(new[] { "edge", "route", "service" }, prerequisites);

            // Hand-authored distinct-asset counts. The fixture's weighted expectations are not read.
            int[] expected = [0, 0, 1, 0, 0];
            var frames = world.GetProperty("checkpoints");
            Assert.Equal(expected.Length, frames.GetArrayLength());

            // Seed trusted capture evidence, not event-derived state. Synthetic path witnesses
            // are bound to production recovery receipts before the real capture/ledger path runs.
            (Guid Id, string ReceiptDigest)[] observed = new (Guid, string)[expected.Length];
            observed[0] = await SeedCheckpointAsync(0);
            observed[1] = await SeedCheckpointAsync(1);

            // Capture by effective time on the forward-only clock. Its receipt still
            // arrives as sequence 2 on day 3, after the route removal (sequence 4).
            var delayedFacts = ReadInventory(frames[1]);
            Assert.True(delayedFacts.Add("route"));
            var delayed = await SeedAsync(1, prerequisites.All(delayedFacts.Contains) ? 1 : 0, delayedFacts, hour: 12);

            for (int day = 2; day < observed.Length; day++)
                observed[day] = await SeedCheckpointAsync(day);

            var originalBaseline = await BindBaselineAsync(observed[0]);
            Assert.InRange(originalBaseline.AcceptedUtc, start, start.AddDays(1));
            Assert.True(frames[0].GetProperty("reconcile").GetBoolean());
            Assert.Equal(0, frames[0].GetProperty("deliveries").GetArrayLength());
            await AssertTrendAsync(0, observed[0].Id, expected[0], originalBaseline.AcceptedUtc);

            var receipts = new Dictionary<int, (Guid Diff, string Fact, AzureInventoryChangeType Kind)>
            {
                [1] = (await DiffAsync(observed[0].Id, observed[1].Id, "edge", AzureInventoryChangeType.ResourceAdded),
                    "edge", AzureInventoryChangeType.ResourceAdded),
                [2] = (await DiffAsync(observed[1].Id, delayed.Id, "route", AzureInventoryChangeType.ResourceAdded),
                    "route", AzureInventoryChangeType.ResourceAdded),
                [3] = (await DiffAsync(delayed.Id, observed[2].Id, "service"), "service", AzureInventoryChangeType.ResourceModified),
                [4] = (await DiffAsync(observed[2].Id, observed[3].Id, "route", AzureInventoryChangeType.ResourceRemoved),
                    "route", AzureInventoryChangeType.ResourceRemoved),
                [6] = (await DiffAsync(observed[3].Id, observed[4].Id, "edge"), "edge", AzureInventoryChangeType.ResourceModified),
            };
            var delivered = new Dictionary<int, InventoryChangeReceipt>();
            int[][] expectedPackets = [[], [1, 1], [3], [4, 2], [4, 6]];
            for (int day = 1; day < observed.Length; day++)
            {
                var frame = frames[day];
                bool reconcile = frame.GetProperty("reconcile").GetBoolean();
                var packets = frame.GetProperty("deliveries");
                Assert.Equal(expectedPackets[day], packets.EnumerateArray().Select(packet => packet.GetProperty("sequence").GetInt32()));
                foreach (var packet in packets.EnumerateArray())
                {
                    int sequence = packet.GetProperty("sequence").GetInt32();
                    var receipt = receipts[sequence];
                    Assert.Equal(receipt.Fact, packet.GetProperty("fact").GetString());
                    Assert.Equal(receipt.Kind != AzureInventoryChangeType.ResourceRemoved, packet.GetProperty("present").GetBoolean());
                    var page = await ReadDeliveryAsync(receipt.Diff);
                    var row = Assert.Single(page.Changes);
                    Assert.Equal(receipt.Kind, row.Kind);
                    Assert.Equal(fixtureAssets[receipt.Fact], row.CloudResourceId);
                    Assert.Equal(FixtureArmId(receipt.Fact), row.AzureResourceId);
                    bool firstDelivery = delivered.TryAdd(sequence, row);
                    if (!firstDelivery)
                        Assert.Equal(delivered[sequence], row);

                    // On reconciliation days a journal row alone cannot establish effective state.
                    if (reconcile)
                        continue;

                    Assert.Equal(firstDelivery ? WriteResult.Recorded : WriteResult.Duplicate,
                        await capture.CaptureAsync(page.Scope.SnapshotId, ct));
                    if (sequence == 2)
                        await AssertTrendAsync(day, observed[day].Id, expected[day]);
                }

                if (reconcile)
                {
                    await AssertTrendAsync(day, observed[day - 1].Id, expected[day - 1]);
                    Assert.Equal(WriteResult.Recorded, await capture.CaptureAsync(observed[day].Id, ct));
                }

                await AssertTrendAsync(day, observed[day].Id, expected[day]);
            }

            Assert.Equal(new[] { 1, 2, 3, 4, 6 }, delivered.Keys.Order());
            var history = await ledger.ListAsync(project, subscription, start, start.AddDays(4), 10, ct);
            Assert.Equal(new[] { observed[4], observed[3], observed[2], delayed, observed[1], observed[0] }
                .Select(item => item.ReceiptDigest), history.Select(row => row.EvidenceSha256));
            Assert.All(history.Where(row => row.CaptureId == observed[2].Id || row.CaptureId == delayed.Id),
                row => Assert.Equal(fixtureAssets["service"], Assert.Single(row.Exposures).AssetId));
            var original = Assert.IsType<Accepted>(await ledger.ReadAcceptanceAsync(project, subscription, designation, ct));
            Assert.Equal(originalBaseline.AcceptedUtc, original.AcceptedUtc);
            Assert.Equal(observed[0].ReceiptDigest, original.Observation.EvidenceSha256);

            Task<(Guid Id, string ReceiptDigest)> SeedCheckpointAsync(int day)
            {
                var frame = frames[day];
                Assert.Equal(day, frame.GetProperty("day").GetInt32());
                Assert.True(frame.GetProperty("coverage").GetBoolean());
                Assert.Equal("v1", frame.GetProperty("scoreVersion").GetString());
                var facts = ReadInventory(frame);
                return SeedAsync(day, prerequisites.All(facts.Contains) ? 1 : 0, facts);
            }

            static HashSet<string> ReadInventory(JsonElement frame) => frame.GetProperty("inventory").EnumerateArray()
                .Select(fact => Assert.IsType<string>(fact.GetString())).ToHashSet(StringComparer.Ordinal);
        }

        async Task<Accepted> BindBaselineAsync((Guid Id, string ReceiptDigest) source)
        {
            await new SqlAzureInventoryBaselineRepository(db).InsertAsync(new AzureInventoryBaselineRecord
            {
                BaselineId = designation, TenantId = project.TenantId, WorkspaceId = project.WorkspaceId,
                ProjectId = project.ProjectId, SnapshotId = source.Id, BaselineKind = AzureInventoryBaselineKind.Security,
                SubscriptionId = subscription.ToString("D"), DesignatedBy = "synthetic-operator", DesignatedUtc = start,
            }, ct);
            Assert.Equal(WriteResult.Recorded, await capture.CaptureAsync(source.Id, ct));
            var first = Assert.Single(await ledger.ListAsync(project, subscription, start, start.AddDays(1), 10, ct));
            Assert.Equal(source.ReceiptDigest, first.EvidenceSha256);
            Assert.Equal(WriteResult.Recorded, await ledger.AcceptAsync(project, designation, source.Id, subscription, first.ProjectionSha256, ct));
            var binding = Assert.IsType<Accepted>(await ledger.ReadAcceptanceAsync(project, subscription, designation, ct));
            Assert.Equal(source.Id, binding.Observation.CaptureId);
            return binding;
        }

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
            var result = await ReadDeliveryAsync(diff);
            Assert.Equal(expected, await capture.CaptureAsync(result.Scope.SnapshotId, ct));
            return result;
        }

        async Task<InventoryChangeJournalPage> ReadDeliveryAsync(Guid diff)
        {
            var result = Assert.IsType<InventoryChangeJournalPage>(await journal.ReadAsync(project, diff, 1, 10, ct));
            Assert.Equal(InventoryChangeOrder.Ordered, result.Order);
            Assert.True(result.BothCapturesComplete);
            Assert.False(result.EstablishesEffectiveState);
            Assert.Single(result.Changes);
            return result;
        }

        async Task<Guid> DiffAsync(Guid before, Guid after, string? fact = null,
            AzureInventoryChangeType kind = AzureInventoryChangeType.ResourceModified)
        {
            Guid id = Guid.NewGuid();
            var persisted = await diffs.InsertDiffAsync(scope, new()
            {
                DiffId = id, SnapshotAId = before, SnapshotBId = after, SubscriptionId = subscription.ToString("D"),
                Summary = new()
                {
                    DiffId = id, SnapshotAId = before, SnapshotBId = after, TotalChanges = 1,
                    ResourceAddedCount = kind == AzureInventoryChangeType.ResourceAdded ? 1 : 0,
                    ResourceRemovedCount = kind == AzureInventoryChangeType.ResourceRemoved ? 1 : 0,
                    ResourceModifiedCount = kind == AzureInventoryChangeType.ResourceModified ? 1 : 0,
                },
                Changes = [new()
                {
                    ChangeId = Guid.NewGuid(), DiffId = id, SnapshotAId = before, SnapshotBId = after,
                    ChangeType = kind, ProvenanceKind = ProvenanceKind.ObservedFact,
                    CloudResourceId = fact is null ? null : fixtureAssets[fact],
                    AzureResourceId = fact is null ? null : FixtureArmId(fact),
                }],
            }, ct);
            return persisted.DiffId;
        }

        string FixtureArmId(string name) =>
            $"/subscriptions/{subscription:D}/resourceGroups/synthetic/providers/Microsoft.Storage/storageAccounts/{name}";

        async Task<(Guid Id, string ReceiptDigest)> SeedAsync(int day, int exposed,
            IReadOnlySet<string>? fixtureFacts = null, int hour = 0)
        {
            DateTime time = start.AddDays(day).AddHours(hour);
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
            var inventory = fixtureFacts is null
                ? assets.Select((asset, index) => Resource(asset, $"fixture{index}")).ToArray()
                : fixtureFacts.Order(StringComparer.Ordinal).Select(fact => Resource(fixtureAssets[fact], fact)).ToArray();

            AzureInventoryResourceRecord Resource(Guid asset, string name) => new()
            {
                ResourceRowId = Guid.NewGuid(), SnapshotId = snapshot, TenantId = project.TenantId, CloudResourceId = asset,
                AzureResourceId = FixtureArmId(name), ResourceType = "Microsoft.Storage/storageAccounts",
            };
            await snapshots.MaterializeSnapshotAsync(scope, snapshot, new()
            {
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CompletenessScore = 1m,
                ContentHashSha256 = Enumerable.Repeat((byte)(hour == 0 ? day : day * 24 + hour), 32).ToArray(),
                CollectorVersion = "synthetic-collector-v1", CaptureMethod = AzureInventoryCaptureMethod.HostedReader,
                ResourceCount = inventory.Length, Resources = inventory,
            }, ct);
            var key = ProjectSnapshotScopeKey.Create(project, snapshot);
            var terminals = fixtureFacts is null ? inventory : inventory.Where(resource => resource.CloudResourceId == assets[0]);
            var rows = terminals.Take(exposed).Select(resource => CreateReachabilityPath(resource.AzureResourceId)).ToList();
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
