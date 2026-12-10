using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed partial class SecureNowFullWorkerRestartSqlIntegrationTests
{
    private const string RemovalArmPrefix = "/subscriptions/" + Subscription + "/resourcegroups/fnd125/providers/";
    private const string RemovedEntry = RemovalArmPrefix + "microsoft.network/publicipaddresses/remove-entry";
    private const string RemovedBridge = RemovalArmPrefix + "microsoft.network/networkinterfaces/remove-bridge";
    private const string RemovedAsset = RemovalArmPrefix + "microsoft.storage/storageaccounts/remove-target";
    private const string RetainedEntry = RemovalArmPrefix + "microsoft.network/publicipaddresses/survive-entry";
    private const string RetainedBridge = RemovalArmPrefix + "microsoft.network/networkinterfaces/survive-bridge";
    private const string RetainedAsset = RemovalArmPrefix + "microsoft.storage/storageaccounts/survive-target";
    private const string RehearsalFindingTitle = "Intended reachability: survive-entry → survive-target";
    private const string DivergentFindingTitle = "Synthetic predecessor title divergence";

    [SkippableFact]
    public Task Actual_worker_compares_journaled_removal_with_full_recomputation() =>
        VerifyHostedRelationshipRemovalAsync(forceMismatch: false);

    [SkippableFact]
    public Task Actual_worker_publishes_full_receipt_despite_relationship_removal_shadow_mismatch() =>
        VerifyHostedRelationshipRemovalAsync(forceMismatch: true);

    [SkippableFact]
    public Task Actual_worker_keeps_two_ordered_diffs_when_inventory_returns_to_baseline() =>
        VerifyHostedRelationshipRemovalAsync(forceMismatch: false, verifyRestorationChain: true);

    [SkippableFact]
    public Task Actual_worker_keeps_full_receipt_when_intermediate_capture_arrives_late() =>
        VerifyHostedRelationshipRemovalAsync(forceMismatch: false, verifyLateIntermediate: true);

    private async Task VerifyHostedRelationshipRemovalAsync(bool forceMismatch, bool verifyRestorationChain = false,
        bool verifyLateIntermediate = false)
    {
        string? workerSetting = Environment.GetEnvironmentVariable(WorkerPathVariable);
        Skip.If(string.IsNullOrWhiteSpace(workerSetting), "Only the opt-in disposable SQL rehearsal supplies the Worker.");
        string workerDll = Path.GetFullPath(workerSetting!);
        Assert.Equal("ArchLucid.Worker.dll", Path.GetFileName(workerDll));
        Assert.True(File.Exists(workerDll), "Build the actual Worker before the FND-125 rehearsal.");

        FocusedBoundaryTestEvidence.Stage(output, "fnd125-fixture-bootstrap");
        var endpoint = RequireLoopback(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable)
            ?? Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable));
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(150));
        CancellationToken ct = budget.Token;
        await using CaptureOnlyFactory factory = new();
        var catalog = RequireLoopback(factory.SqlConnectionString);
        Assert.Equal(endpoint.DataSource, catalog.DataSource);
        Assert.True(catalog.InitialCatalog.StartsWith(CatalogPrefix, StringComparison.Ordinal)
            && Guid.TryParseExact(catalog.InitialCatalog[CatalogPrefix.Length..], "N", out _));
        catalog.Pooling = false;
        catalog.ApplicationName = WorkerSqlName;
        string cs = catalog.ConnectionString;
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        using IServiceScope readers = factory.Services.CreateScope();
        var services = readers.ServiceProvider;
        var inventory = services.GetRequiredService<IAzureInventorySnapshotRepository>();
        var packages = services.GetRequiredService<IAzureExtractorPackageRepository>();
        var findings = services.GetRequiredService<IProjectScopedOperationalSecurityFindingRepository>();
        var diffs = services.GetRequiredService<IAzureInventoryDiffRepository>();
        ScopeContext scope = new() { TenantId = ScopeIds.DefaultTenant, WorkspaceId = ScopeIds.DefaultWorkspace, ProjectId = ScopeIds.DefaultProject };
        var project = ProjectScopeKey.From(scope);
        var connections = new SqlConnectionFactory(cs);
        var scopeProvider = new FixtureScopeProvider(scope);
        var jobs = new SqlSecureNowAnalysisRecoveryJobs(connections, scopeProvider);
        var checkpoints = new SqlAnalysisRecoveryRepository(connections, scopeProvider);
        var paths = new SqlSecurityEvidencePathRepository(connections);
        var coverage = new SqlSecurityEvidencePathSearchCoverageRepository(connections);
        var journal = new InventoryChangeJournal(inventory, diffs, scopeProvider);
        string pin = WorkerSecureNowRecoveryPin(workerDll, dependencyAware: true);
        Guid before = Guid.NewGuid(), candidate = Guid.NewGuid(), control = Guid.NewGuid();
        Guid lateIntermediate = verifyLateIntermediate ? Guid.NewGuid() : Guid.Empty;
        bool shadowEnabled = !verifyRestorationChain && !verifyLateIntermediate;
        DateTime firstObservation = DateTime.UtcNow.AddMinutes(-2);
        var allResources = new (string ArmId, string Type, Guid CloudResource)[]
        {
            (RemovedEntry, "Microsoft.Network/publicIPAddresses", Guid.NewGuid()),
            (RemovedBridge, "Microsoft.Network/networkInterfaces", Guid.NewGuid()),
            (RemovedAsset, "Microsoft.Storage/storageAccounts", Guid.NewGuid()),
            (RetainedEntry, "Microsoft.Network/publicIPAddresses", Guid.NewGuid()),
            (RetainedBridge, "Microsoft.Network/networkInterfaces", Guid.NewGuid()),
            (RetainedAsset, "Microsoft.Storage/storageAccounts", Guid.NewGuid()),
        };

        // The baseline, target, and full control are admitted atomically with their own capture.
        // The running Worker cannot race the fixture by repairing an unadmitted complete capture.
        await AdmitCaptureAsync(before, firstObservation, keepRemovedEdge: true, forceFull: true);
        ConcurrentQueue<string> shadowEvents = new();
        using Process worker = StartWorker(workerDll, cs, line =>
        {
            if (line.Contains("SecureNow relationship removal shadow.", StringComparison.Ordinal))
                shadowEvents.Enqueue(line);
        }, dependencyAware: true, relationshipRemovalShadowSnapshot: shadowEnabled ? candidate : null);
        try
        {
            FocusedBoundaryTestEvidence.Stage(output, "fnd125-baseline-full");
            var baseline = await ReadFullPublicationAsync(before, expectedPrior: null);
            var original = await ReadFindingAsync(baseline.Rows, before, RemovedEntry, RemovedBridge, RemovedAsset);
            var unaffected = await ReadFindingAsync(baseline.Rows, before, RetainedEntry, RetainedBridge, RetainedAsset);
            Assert.NotEqual(original.FindingId, unaffected.FindingId);
            Assert.Equal(RehearsalFindingTitle, unaffected.Title);
            Assert.Equal(2, baseline.Rows.Count(row => row.Path.PathKind == PathKind.IntendedReachability));

            if (forceMismatch)
            {
                // Deliberately perturb only one predecessor projection in the disposable fixture.
                // Its published path receipt, capture, and target/control evidence stay untouched.
                await using SqlConnection sql = new(cs);
                await sql.OpenAsync(ct);
                await using SqlCommand update = new("""
                    UPDATE dbo.OperationalSecurityFindings SET Title = @changed
                    WHERE TenantId=@tenant AND WorkspaceId=@workspace AND ProjectId=@project
                      AND FindingId=@finding AND PathId=@path AND RawEvidenceReference=@evidence
                      AND Title=@original;
                    """, sql) { CommandTimeout = 10 };
                update.Parameters.AddWithValue("@tenant", scope.TenantId);
                update.Parameters.AddWithValue("@workspace", scope.WorkspaceId);
                update.Parameters.AddWithValue("@project", scope.ProjectId);
                update.Parameters.AddWithValue("@finding", unaffected.FindingId);
                update.Parameters.AddWithValue("@path", unaffected.PathId!.Value);
                update.Parameters.AddWithValue("@evidence", $"snapshot:{before:D}");
                update.Parameters.AddWithValue("@original", RehearsalFindingTitle);
                update.Parameters.AddWithValue("@changed", DivergentFindingTitle);
                Assert.Equal(1, await update.ExecuteNonQueryAsync(ct));
                Assert.Equal(DivergentFindingTitle, (await findings.TryGetByIdInScopeAsync(project, unaffected.FindingId, ct))?.Title);
            }

            if (verifyLateIntermediate)
                await StageCaptureAsync(lateIntermediate, firstObservation.AddSeconds(1));
            FocusedBoundaryTestEvidence.Stage(output, verifyLateIntermediate ? "fnd125-newer-before-intermediate"
                : verifyRestorationChain ? "fnd125-normal-removal-admission"
                : forceMismatch ? "fnd125-shadow-mismatch" : "fnd125-shadow-parity");
            await AdmitCaptureAsync(candidate, firstObservation.AddSeconds(verifyLateIntermediate ? 2 : 1),
                keepRemovedEdge: false, forceFull: false);
            var observed = await ReadFullPublicationAsync(candidate, before);
            var surviving = await ReadFindingAsync(observed.Rows, candidate, RetainedEntry, RetainedBridge, RetainedAsset);
            Assert.Equal(RehearsalFindingTitle, surviving.Title);
            Assert.Single(observed.Rows, row => row.Path.PathKind == PathKind.IntendedReachability);

            var summary = Assert.IsType<AzureInventoryDiffSummaryRecord>(await diffs.TryGetBySnapshotPairAsync(scope, before, candidate, ct));
            var removed = Assert.Single(await diffs.ListChangesByDiffIdAsync(scope, summary.DiffId, ct));
            Assert.Equal(AzureInventoryChangeType.RelationshipRemoved, removed.ChangeType);
            Assert.Equal(GraphEdgeTypes.ConnectsTo, removed.Property);
            Assert.Equal(RemovedBridge, removed.AzureResourceId, StringComparer.OrdinalIgnoreCase);
            Assert.Equal(RemovedAsset, removed.OldValue, StringComparer.OrdinalIgnoreCase);
            Assert.Null(removed.NewValue);
            var page = Assert.IsType<InventoryChangeJournalPage>(await journal.ReadAsync(project, summary.DiffId, 1, 100, ct));
            Assert.Equal(ProjectSnapshotScopeKey.Create(project, candidate), page.Scope);
            Assert.Equal(before, page.PriorSnapshotId);
            Assert.Equal(InventoryChangeOrder.Ordered, page.Order);
            Assert.True(page.BothCapturesComplete);
            Assert.Equal(removed.ChangeId, Assert.Single(page.Changes).ChangeId);

            if (shadowEnabled)
            {
                await WaitForAsync(worker, () => Task.FromResult(!shadowEvents.IsEmpty),
                    "the actual Worker did not emit a relationship removal shadow decision", ct);
                string log = Assert.Single(shadowEvents);
                Assert.Contains($"SnapshotId={candidate:D} DiffId={summary.DiffId:D}", log, StringComparison.OrdinalIgnoreCase);
                Assert.Contains(forceMismatch
                    ? "Outcome=mismatch Reason=finding_projection_mismatch"
                    : "Outcome=equivalent Reason=intended_reachability_and_linked_findings", log, StringComparison.Ordinal);
            }

            Guid controlPrior = candidate;
            var final = observed;
            var finalRetained = surviving;
            OperationalSecurityFindingRecord? finalRestored = null;

            if (verifyRestorationChain)
            {
                FocusedBoundaryTestEvidence.Stage(output, "fnd125-normal-restoration-admission");
                Guid restored = Guid.NewGuid();
                await AdmitCaptureAsync(restored, firstObservation.AddSeconds(2), keepRemovedEdge: true, forceFull: false);
                final = await ReadFullPublicationAsync(restored, candidate);
                controlPrior = restored;

                // A and C have the same inventory, but B recorded a genuine removal.
                // C must publish new evidence rather than reuse A or bypass B as its predecessor.
                Assert.Equal(2, final.Rows.Count(row => row.Path.PathKind == PathKind.IntendedReachability));
                finalRetained = await ReadFindingAsync(final.Rows, restored, RetainedEntry, RetainedBridge, RetainedAsset);
                finalRestored = await ReadFindingAsync(final.Rows, restored, RemovedEntry, RemovedBridge, RemovedAsset);
                Assert.Equal(FindingShape(original), FindingShape(finalRestored));
                Assert.Equal(FindingShape(surviving), FindingShape(finalRetained));
                var initialCapture = Assert.IsType<AzureInventorySnapshotRecord>(
                    await inventory.TryGetBySnapshotIdAsync(scope, before, ct));
                var restoredCapture = Assert.IsType<AzureInventorySnapshotRecord>(
                    await inventory.TryGetBySnapshotIdAsync(scope, restored, ct));
                Assert.Equal(initialCapture.ContentHashSha256, restoredCapture.ContentHashSha256);

                var restoration = Assert.IsType<AzureInventoryDiffSummaryRecord>(
                    await diffs.TryGetBySnapshotPairAsync(scope, candidate, restored, ct));
                var added = Assert.Single(await diffs.ListChangesByDiffIdAsync(scope, restoration.DiffId, ct));
                Assert.Equal(AzureInventoryChangeType.RelationshipAdded, added.ChangeType);
                Assert.Equal(GraphEdgeTypes.ConnectsTo, added.Property);
                Assert.Equal(RemovedBridge, added.AzureResourceId, StringComparer.OrdinalIgnoreCase);
                Assert.Null(added.OldValue);
                Assert.Equal(RemovedAsset, added.NewValue, StringComparer.OrdinalIgnoreCase);
                Assert.NotEqual(removed.ChangeId, added.ChangeId);

                var windowReader = new SecureNowReassessmentJournalWindow(journal, TimeProvider.System);
                var restoredScope = ProjectSnapshotScopeKey.Create(project, restored);
                Guid subscription = Guid.ParseExact(Subscription, "D");
                var maxAge = TimeSpan.FromMinutes(10);
                var maxSpan = TimeSpan.FromMinutes(1);
                var window = await windowReader.ReadAsync(restoredScope, before, subscription,
                    [summary.DiffId, restoration.DiffId], maxAge, maxSpan, ct);
                Assert.Null(window.Rejection);
                Assert.True(window.WholeScopeRequired);
                Assert.Collection(window.Transitions,
                    first =>
                    {
                        Assert.Equal((before, candidate, summary.DiffId), (first.Source, first.Target, first.Diff));
                        var change = Assert.Single(first.Changes);
                        Assert.Equal(removed.ChangeId, change.ChangeId);
                        Assert.Equal(AzureInventoryChangeType.RelationshipRemoved, change.Kind);
                    },
                    second =>
                    {
                        Assert.Equal((candidate, restored, restoration.DiffId), (second.Source, second.Target, second.Diff));
                        var change = Assert.Single(second.Changes);
                        Assert.Equal(added.ChangeId, change.ChangeId);
                        Assert.Equal(AzureInventoryChangeType.RelationshipAdded, change.Kind);
                    });
                var omittedIntermediate = await windowReader.ReadAsync(restoredScope, before, subscription,
                    [restoration.DiffId], maxAge, maxSpan, ct);
                Assert.Equal("journal_lineage_missing", omittedIntermediate.Rejection);
                Assert.Empty(omittedIntermediate.Transitions);
            }

            if (verifyLateIntermediate)
            {
                var pending = Assert.IsType<AzureInventorySnapshotRecord>(
                    await inventory.TryGetBySnapshotIdAsync(scope, lateIntermediate, ct));
                Assert.Equal(AzureInventoryCaptureStatus.Pending, pending.CaptureStatus);
                Assert.Null(await jobs.TryGetAsync(project, lateIntermediate, ct));

                FocusedBoundaryTestEvidence.Stage(output, "fnd125-late-intermediate-admission");
                // B is older than the already published C, but it removes the other path.
                // It is admitted through normal materialization, not a manual job insertion.
                await AdmitCaptureAsync(lateIntermediate, firstObservation.AddSeconds(1), keepRemovedEdge: true,
                    forceFull: false, headerAlreadyStaged: true, keepRetainedEdge: false);
                var middle = await ReadFullPublicationAsync(lateIntermediate, before);
                Assert.Single(middle.Rows, row => row.Path.PathKind == PathKind.IntendedReachability);
                var middleFinding = await ReadFindingAsync(middle.Rows, lateIntermediate, RemovedEntry, RemovedBridge, RemovedAsset);
                Assert.Equal(FindingShape(original), FindingShape(middleFinding));

                var middleDiff = Assert.IsType<AzureInventoryDiffSummaryRecord>(
                    await diffs.TryGetBySnapshotPairAsync(scope, before, lateIntermediate, ct));
                var middleRemoval = Assert.Single(await diffs.ListChangesByDiffIdAsync(scope, middleDiff.DiffId, ct));
                Assert.Equal(AzureInventoryChangeType.RelationshipRemoved, middleRemoval.ChangeType);
                Assert.Equal(GraphEdgeTypes.ConnectsTo, middleRemoval.Property);
                Assert.Equal(RetainedBridge, middleRemoval.AzureResourceId, StringComparer.OrdinalIgnoreCase);
                Assert.Equal(RetainedAsset, middleRemoval.OldValue, StringComparer.OrdinalIgnoreCase);
                Assert.Null(middleRemoval.NewValue);

                var windowReader = new SecureNowReassessmentJournalWindow(journal, TimeProvider.System);
                var invalidSequence = await windowReader.ReadAsync(ProjectSnapshotScopeKey.Create(project, candidate),
                    before, Guid.ParseExact(Subscription, "D"), [middleDiff.DiffId, summary.DiffId],
                    TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(1), ct);
                Assert.Equal("journal_lineage_missing", invalidSequence.Rejection);
                Assert.Empty(invalidSequence.Transitions);
                Assert.Null(await diffs.TryGetBySnapshotPairAsync(scope, lateIntermediate, candidate, ct));

                // The late arrival must not silently rebind C or replace its receipt.
                var candidateAfterLateArrival = await ReadFullPublicationAsync(candidate, before);
                Assert.Equal(observed.Reference, candidateAfterLateArrival.Reference);
                var candidateFinding = await ReadFindingAsync(candidateAfterLateArrival.Rows, candidate,
                    RetainedEntry, RetainedBridge, RetainedAsset);
                Assert.Equal(FindingShape(surviving), FindingShape(candidateFinding));
            }

            FocusedBoundaryTestEvidence.Stage(output, "fnd125-independent-full-control");
            await AdmitCaptureAsync(control, firstObservation.AddSeconds(verifyRestorationChain || verifyLateIntermediate ? 3 : 2),
                keepRemovedEdge: verifyRestorationChain, forceFull: true);
            var independentlyFull = await ReadFullPublicationAsync(control, controlPrior);
            var controlFinding = await ReadFindingAsync(independentlyFull.Rows, control, RetainedEntry, RetainedBridge, RetainedAsset);
            Assert.Equal(verifyRestorationChain ? 2 : 1,
                independentlyFull.Rows.Count(row => row.Path.PathKind == PathKind.IntendedReachability));
            Assert.Equal(final.Receipt.Evidence, independentlyFull.Receipt.Evidence);
            Assert.Equal(baseline.Receipt.Configuration, observed.Receipt.Configuration);
            Assert.Equal(final.Receipt.Configuration, independentlyFull.Receipt.Configuration);
            Assert.Equal(final.Receipt.AlgorithmSetVersion, independentlyFull.Receipt.AlgorithmSetVersion);
            Assert.Equal(FindingShape(finalRetained), FindingShape(controlFinding));

            if (finalRestored is not null)
            {
                var restoredControl = await ReadFindingAsync(independentlyFull.Rows, control, RemovedEntry, RemovedBridge, RemovedAsset);
                Assert.Equal(FindingShape(finalRestored), FindingShape(restoredControl));
                Assert.Equal(final.Reference, (await checkpoints.ReadAsync(Key(controlPrior, "job"), ct))?.ResultReference);
                Assert.Equal(observed.Reference, (await checkpoints.ReadAsync(Key(candidate, "job"), ct))?.ResultReference);
            }
            Assert.Equal(baseline.Reference, (await checkpoints.ReadAsync(Key(before, "job"), ct))?.ResultReference);
            // The shadow may observe a divergent predecessor projection but must not repair or rewrite it.
            var storedPredecessor = Assert.IsType<OperationalSecurityFindingRecord>(
                await findings.TryGetByIdInScopeAsync(project, unaffected.FindingId, ct));
            Assert.Equal(forceMismatch ? DivergentFindingTitle : RehearsalFindingTitle, storedPredecessor.Title);
        }
        finally
        {
            await StopAsync(worker);
        }

        if (shadowEnabled)
            Assert.Single(shadowEvents);
        else
            Assert.Empty(shadowEvents);

        AnalysisRecoveryStageKey Key(Guid snapshot, string stage) => new(project, "securenow", snapshot, stage);

        async Task StageCaptureAsync(Guid snapshot, DateTime captured)
        {
            Guid package = Guid.NewGuid();
            await packages.InsertAsync(new AzureExtractorPackageRecord
            {
                PackageId = package, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                CreatedUtc = captured, CollectionTimestampUtc = captured, SchemaVersion = 1, SubscriptionId = Subscription,
                OriginalFileName = "fnd125-synthetic.zip", ManifestJson = "{}", PackageBytes = [0x50, 0x4b],
            }, ct);
            await inventory.InsertHeaderAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshot, PackageId = package, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId, SubscriptionId = Subscription, CapturedUtc = captured, CreatedUtc = captured,
                UpdatedUtc = captured, CaptureVersion = "fnd125-fixture-v1", CaptureStatus = AzureInventoryCaptureStatus.Pending,
            }, ct);
        }

        async Task AdmitCaptureAsync(Guid snapshot, DateTime captured, bool keepRemovedEdge, bool forceFull,
            bool headerAlreadyStaged = false, bool keepRetainedEdge = true)
        {
            if (!headerAlreadyStaged)
                await StageCaptureAsync(snapshot, captured);
            var resources = allResources.Select(row => new AzureInventoryResourceRecord
            {
                ResourceRowId = Guid.NewGuid(), SnapshotId = snapshot, TenantId = scope.TenantId, CloudResourceId = row.CloudResource,
                AzureResourceId = row.ArmId, ResourceType = row.Type, SubscriptionId = Subscription, Region = "eastus", ResourceGroup = "fnd125",
            }).ToArray();
            List<AzureInventoryResourceRelationshipWrite> edges =
            [
                Edge(RemovedEntry, RemovedBridge, GraphEdgeTypes.Exposes),
                Edge(RetainedEntry, RetainedBridge, GraphEdgeTypes.Exposes),
            ];

            if (keepRetainedEdge)
                edges.Add(Edge(RetainedBridge, RetainedAsset, GraphEdgeTypes.ConnectsTo));

            if (keepRemovedEdge)
                edges.Add(Edge(RemovedBridge, RemovedAsset, GraphEdgeTypes.ConnectsTo));
            await inventory.MaterializeSnapshotAsync(scope, snapshot, new AzureInventorySnapshotMaterializeWriteRequest
            {
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CaptureMethod = AzureInventoryCaptureMethod.CustomerScript,
                SubscriptionId = Subscription, CollectorVersion = "fnd125-fixture-v1", CompletenessScore = 1m, Resources = resources,
                ResourceCount = resources.Length, Relationships = edges, RelationshipCount = edges.Count,
                ContentHashSha256 = HashFixtureInventory(resources, edges),
                AnalysisRecovery = new SecureNowAnalysisRecoveryAdmission(pin, forceFull, 120),
            }, ct);
        }

        async Task<(SecureNowDependencyReceipt Receipt, string Reference, SecurityEvidencePathWithHops[] Rows)> ReadFullPublicationAsync(
            Guid snapshot, Guid? expectedPrior)
        {
            await WaitForAsync(worker, async () =>
            {
                string? status = (await jobs.TryGetAsync(project, snapshot, ct))?.Outcome;

                if (status is null)
                    return false;
                Assert.Equal("succeeded", status);
                return true;
            }, "the actual Worker did not publish the FND-125 job", ct);

            var prior = Assert.IsType<AnalysisRecoveryClaim>(await checkpoints.ReadAsync(Key(snapshot, "securenow.prior_snapshot"), ct));
            Assert.Equal(expectedPrior, JsonSerializer.Deserialize<Guid?>(Assert.IsType<string>(prior.ResultReference)));
            var plan = Assert.IsType<AnalysisRecoveryClaim>(await checkpoints.ReadAsync(Key(snapshot, "securenow.reuse_plan"), ct));
            Assert.Equal("full_recompute", JsonSerializer.Deserialize<string>(Assert.IsType<string>(plan.ResultReference)));
            Assert.Equal("succeeded", (await checkpoints.ReadAsync(Key(snapshot, "securenow.reachability"), ct))?.State);
            Assert.Null(await checkpoints.ReadAsync(Key(snapshot, "securenow.carry_forward"), ct));

            var saved = Assert.IsType<AnalysisRecoveryClaim>(await checkpoints.ReadAsync(Key(snapshot, "job"), ct));
            var full = RequireDependencyReceipt(saved, snapshot);
            Assert.Null(full.PriorSnapshotId);
            Assert.Null(full.PriorPathReceiptSha256);
            Assert.Matches("^[0-9A-F]{64}$", Assert.IsType<string>(full.AlgorithmSetVersion));
            Assert.Empty(await coverage.ListBySnapshotAsync(scope, snapshot, ct));
            var rows = await paths.ListWithHopsBySnapshotAsync(ProjectSnapshotScopeKey.Create(project, snapshot), ct);
            var witnessed = rows.Where(row => SecureNowDependencyInputs.CarryForwardPathKind(row.Path.PathKind))
                .OrderBy(row => row.Path.PathId).ToArray();
            Assert.Equal(full.Paths, AnalysisDependencyFingerprint.Digest(witnessed.Select(row => new
            {
                row.Path.PathId, row.Path.CanonicalHopHashSha256, row.Path.PathKind, row.Path.CrownJewelAssertionId,
                row.Path.PathConfidenceBand, Hops = row.Hops.OrderBy(hop => hop.HopOrdinal).ToArray(),
            }).ToArray()));
            return (full, saved.ResultReference!, witnessed);
        }

        async Task<OperationalSecurityFindingRecord> ReadFindingAsync(SecurityEvidencePathWithHops[] rows, Guid snapshot,
            string entry, string bridge, string asset)
        {
            var path = Assert.Single(rows, row => row.Path.PathKind == PathKind.IntendedReachability
                && row.Hops.Any(hop => string.Equals(hop.ToNodeId, asset, StringComparison.OrdinalIgnoreCase)));
            var ordered = path.Hops.OrderBy(hop => hop.HopOrdinal).ToArray();
            Assert.Equal(new[]
            {
                (1, entry, GraphEdgeTypes.Exposes, bridge, ProvenanceKind.ObservedFact),
                (2, bridge, GraphEdgeTypes.ConnectsTo, asset, ProvenanceKind.ObservedFact),
            }, ordered.Select(hop => (hop.HopOrdinal, hop.FromNodeId, hop.EdgeType, hop.ToNodeId, hop.ProvenanceKind)).ToArray());
            Assert.All(ordered, hop => Assert.Equal(
                $"snapshot:{snapshot:D}:{hop.EdgeType}:{hop.FromNodeId}->{hop.ToNodeId}", hop.EvidenceReference));
            Assert.Equal(SecurityEvidencePathCanonicalHash.ComputeSha256(ordered), path.Path.CanonicalHopHashSha256);
            Guid id = Assert.Single(await findings.ListFindingIdsByPathIdInScopeAsync(project, path.Path.PathId, ct));
            var finding = Assert.IsType<OperationalSecurityFindingRecord>(await findings.TryGetByIdInScopeAsync(project, id, ct));
            Assert.Equal(path.Path.PathId, finding.PathId);
            Assert.Equal(asset, finding.ExternalResourceId);
            Assert.Equal($"snapshot:{snapshot:D}", finding.RawEvidenceReference);
            Assert.Equal(Convert.ToHexStringLower(path.Path.CanonicalHopHashSha256), finding.SourceFindingId);
            return finding;
        }

        static (string Title, string? Description, string? Severity, string? ResourceType, string? Control,
            Guid? Resource, string? BusinessCriticality, string? BlastRadius)
            FindingShape(OperationalSecurityFindingRecord row) =>
            (row.Title, row.Description, row.Severity, row.ResourceType, row.ControlId, row.CloudResourceId,
                row.BusinessCriticality, row.BlastRadius);
    }

    private static AzureInventoryResourceRelationshipWrite Edge(string from, string to, string kind) =>
        new() { FromAzureResourceId = from, ToAzureResourceId = to, RelationshipType = kind, ProvenanceKind = ProvenanceKind.ObservedFact };

    private static byte[] HashFixtureInventory(IReadOnlyList<AzureInventoryResourceRecord> resources,
        IReadOnlyList<AzureInventoryResourceRelationshipWrite> edges)
    {
        // Match the materializer's canonical domain hash for the fixture's resources and relationships.
        var text = new StringBuilder();

        foreach (var row in resources.OrderBy(row => row.AzureResourceId, StringComparer.Ordinal))
            text.Append(row.AzureResourceId).Append('|').Append(row.ResourceType).Append(';');

        foreach (var row in edges.OrderBy(row => row.FromAzureResourceId, StringComparer.Ordinal)
                     .ThenBy(row => row.ToAzureResourceId, StringComparer.Ordinal).ThenBy(row => row.RelationshipType, StringComparer.Ordinal)
                     .ThenBy(row => row.ProvenanceKind))
            text.Append(row.FromAzureResourceId).Append('>').Append(row.ToAzureResourceId).Append('|').Append(row.RelationshipType)
                .Append('|').Append((int)row.ProvenanceKind).Append(';');
        return SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()));
    }
}
