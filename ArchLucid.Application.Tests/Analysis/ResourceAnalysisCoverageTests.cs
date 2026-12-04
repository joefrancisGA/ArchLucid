using System.Text.Json;

using ArchLucid.Application.Findings;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.ArtifactSynthesis.Classifiers;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services.Findings;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging.Abstractions;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ResourceAnalysisCoverageTests
{
    private const string Id = "/subscriptions/s/resourceGroups/g/providers/Microsoft.Storage/storageAccounts/a";
    private const string Storage = "Microsoft.Storage/storageAccounts";
    private static readonly DateTime AsOf = new(2026, 11, 28, 15, 0, 0, DateTimeKind.Utc);
    private static ScopeContext Scope => new()
    {
        TenantId = new("11111111-1111-4111-8111-111111111111"),
        WorkspaceId = new("22222222-2222-4222-8222-222222222222"),
        ProjectId = new("33333333-3333-4333-8333-333333333333"),
    };
    private static Guid SnapshotId => new("44444444-4444-4444-8444-444444444444");

    [Fact]
    public void Completed_dimension_with_qualified_proof_is_distinguished_from_an_empty_aggregate()
    {
        var fixture = Fixture.Create();

        Assert.False(fixture.Assess([]).CanAssertAbsence);
        Assert.Equal(Reason.NotRun, Assert.Single(fixture.Assess([]).Cells).Reason);

        var without = fixture.Assess([fixture.Receipt(Execution.Completed, 0)]);
        Assert.True(without.CanAssertAbsence);
        Assert.Equal(State.EvaluatedWithoutFindings, Assert.Single(without.Cells).State);

        var withFindings = fixture.Assess([fixture.Receipt(Execution.Completed, 2)]);
        var positive = Assert.Single(withFindings.Cells);
        Assert.Equal(State.EvaluatedWithFindings, positive.State);
        Assert.Equal(2, positive.FindingCount);
        Assert.False(withFindings.CanAssertAbsence);
    }

    [Theory]
    [InlineData(Execution.Skipped, EvidenceGap.None, State.Unknown, Reason.Skipped)]
    [InlineData(Execution.Unrecorded, EvidenceGap.None, State.Unknown, Reason.NotRun)]
    [InlineData(Execution.Partial, EvidenceGap.None, State.Partial, Reason.ExecutionPartial)]
    [InlineData(Execution.Completed, EvidenceGap.PermissionDenied, State.Partial, Reason.PermissionDenied)]
    [InlineData(Execution.Completed, EvidenceGap.IncompleteCollection, State.Partial, Reason.IncompleteCollection)]
    [InlineData(Execution.Completed, EvidenceGap.InvalidInput, State.Partial, Reason.InvalidInput)]
    [InlineData(Execution.Failed, EvidenceGap.None, State.Failed, Reason.ExecutionFailed)]
    [InlineData(Execution.TimedOut, EvidenceGap.None, State.Failed, Reason.TimedOut)]
    public void Execution_and_evidence_gaps_are_never_turned_into_clean_results(Execution execution, EvidenceGap input,
        State expected, Reason reason)
    {
        var fixture = Fixture.Create();
        var summary = fixture.Assess([fixture.Receipt(execution, 0) with { Gap = input }]);
        var cell = Assert.Single(summary.Cells);
        Assert.Equal(expected, cell.State);
        Assert.Equal(reason, cell.Reason);
        Assert.Null(cell.FindingCount);
        Assert.False(summary.CanAssertAbsence);
    }

    [Fact]
    public void Shape_drift_explicit_policy_exclusion_and_unsupported_type_are_different()
    {
        var fixture = Fixture.Create();
        var completed = fixture.Receipt(Execution.Completed, 0);
        var drift = fixture.Engine with { Schema = new("active-schema", 9) };
        var unversioned = fixture.Engine with { ModuleBuildId = null };
        var excluded = completed with
        {
            Observations = new(new Dictionary<string, bool> { ["in-scope"] = false },
                new Dictionary<string, bool>()),
        };

        Assert.Equal(State.Unknown, Assert.Single(fixture.Assess([completed with { Engine = drift }], engine: drift).Cells).State);
        Assert.Equal(Reason.InvalidOrUnboundReceipt,
            Assert.Single(fixture.Assess([completed with { Engine = unversioned }], engine: unversioned).Cells).Reason);
        Assert.Equal(State.NotApplicable, Assert.Single(fixture.Assess([excluded]).Cells).State);
        Assert.False(fixture.Assess([excluded]).CanAssertAbsence);
        var future = fixture.Assess([completed], resources: [new(Id, "Microsoft.New/preview")]);
        Assert.Equal(State.Unsupported, Assert.Single(future.Cells).State);
        Assert.Equal("Microsoft.New/preview", future.Cells[0].Resource.Type);
    }

    [Fact]
    public void Partial_capture_preserves_verified_rows_without_claiming_complete_coverage()
    {
        var fixture = Fixture.Create();
        var report = fixture.Assess([fixture.Receipt(Execution.Completed, 0)], capture: Capture.Partial);
        Assert.Equal(State.EvaluatedWithoutFindings, Assert.Single(report.Cells).State);
        Assert.Equal(AnalysisCoverageStates.Incomplete, report.CoverageState);
        Assert.False(report.CanAssertAbsence);
    }

    [Fact]
    public void Wrong_scope_stale_evidence_and_duplicate_claims_do_not_certify_a_row()
    {
        var fixture = Fixture.Create();
        var completed = fixture.Receipt(Execution.Completed, 0);
        var stale = fixture.Pin with { EvidenceFingerprint = new string('b', 64) };
        var other = fixture.Pin with
        {
            Scope = ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid()), SnapshotId),
        };

        Assert.Null(fixture.Assessor.Assess(other, new(fixture.Pin, Capture.Complete, [new(Id, Storage)]),
            fixture.Engine, [completed]).Pin);
        Assert.Empty(fixture.Assessor.Assess(other, new(fixture.Pin, Capture.Complete, [new(Id, Storage)]),
            fixture.Engine, [completed]).Cells);
        Assert.False(fixture.Assess([completed with { Binding = other }]).CanAssertAbsence);
        Assert.False(fixture.Assess([completed with { Binding = stale }]).CanAssertAbsence);
        Assert.Equal(Reason.AmbiguousReceipt, Assert.Single(fixture.Assess([completed, completed]).Cells).Reason);
        var duplicate = fixture.Assess([completed], resources: [new(Id, Storage), new(Id.ToUpperInvariant(), Storage)]);
        Assert.Equal(2, duplicate.Cells.Count);
        Assert.All(duplicate.Cells, row => Assert.Equal(Reason.AmbiguousInventoryIdentity, row.Reason));
    }

    [Fact]
    public async Task Authority_classifier_observations_and_held_check_survive_emit_and_prevent_zero_findings_absence()
    {
        const string json = """
            [{"resourceId":"/a","resourceType":"Microsoft.Storage/storageAccounts","properties":{"allowBlobPublicAccess":false}},
             {"resourceId":"/b","resourceType":"Microsoft.Storage/storageAccounts","properties":{"unrelated":"preserved"}},
             {"resourceId":"/c","resourceType":"Microsoft.Future/kind","properties":{"original":"preserved"}}]
            """;
        var registry = ActualRegistry();
        var observer = AzureInventoryBaselineResourceCoverage.TryCreate(registry, Scope, SnapshotId, json,
            new HashSet<string> { "partner-custom-control" })!;
        Assert.Empty(AzureInventorySecurityBaselineClassifier.ClassifyFromResourcesJson(json, observer.Record));
        var report = observer.Assess(CancellationToken.None);
        Assert.Equal([State.EvaluatedWithoutFindings, State.Partial, State.Unsupported], report.Cells.Select(row => row.State));

        var ledger = new HeldCheckLedger();
        Assert.True(report.HasGap);
        ledger.RecordResourceCoverageGap();
        var context = new FindingsStageContext
        {
            RunId = SnapshotId, ContextSnapshotId = SnapshotId, GraphSnapshot = new(),
            AnalysisContext = new FindingAnalysisContext { RunId = SnapshotId, ContextSnapshotId = SnapshotId, HeldCheckLedger = ledger },
            Snapshot = new FindingsSnapshot { CreatedUtc = AsOf },
        };
        var emit = new FindingsSnapshotEmitStage(NullLogger<FindingsSnapshotEmitStage>.Instance);
        var snapshot = await emit.ExecuteAsync(context, CancellationToken.None);
        var jsonSnapshot = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var recovered = JsonSerializer.Deserialize<FindingsSnapshot>(jsonSnapshot, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var final = AuthorityAnalysisCoverage.Evaluate(recovered);

        Assert.Equal(FindingsSnapshotGenerationStatus.Complete, recovered.GenerationStatus);
        Assert.False(AuthorityAnalysisCoverage.HasCommitBlockingFailures(recovered));
        Assert.Empty(recovered.Findings);
        Assert.True(recovered.ResourceAnalysisCoverageIncomplete);
        Assert.Equal(AnalysisCoverageStates.Incomplete, final.State);
        Assert.Contains("resource_analysis_coverage_incomplete", final.ReasonCodes);
        Assert.False(final.CanAssertAbsence);
    }

    [Fact]
    public void SecureNow_requires_real_resource_visits_even_with_a_succeeded_stage()
    {
        var scope = Scope;
        Guid cloudId = new("55555555-5555-4555-8555-555555555555");
        Guid rowId = new("66666666-6666-4666-8666-666666666666");
        Guid pathId = new("77777777-7777-4777-8777-777777777777");
        AzureInventorySnapshotDetailReadModel input = new()
        {
            Header = new()
            {
                SnapshotId = SnapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                CapturedUtc = AsOf, CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CompletenessScore = 1m,
                ContentHashSha256 = new byte[32],
            },
            Resources =
            [
                new() { ResourceRowId = rowId, TenantId = scope.TenantId, SnapshotId = SnapshotId, CloudResourceId = cloudId,
                    AzureResourceId = Id, ResourceType = Storage },
                new() { TenantId = scope.TenantId, SnapshotId = SnapshotId, AzureResourceId = Id + "b", ResourceType = Storage },
            ],
            Properties =
            [
                new() { ResourceRowId = rowId, PropertyKey = "publicNetworkAccess", PropertyValue = "Disabled" },
                new() { ResourceRowId = rowId, PropertyKey = "terraform.public_network_access_enabled", PropertyValue = "false" },
            ],
            Relationships = [new() { FromAzureResourceId = Id, ToAzureResourceId = Id + "b", RelationshipType = "observed" }],
        };
        var observer = FourRealityDriftResourceCoverage.TryCreate(ActualRegistry(), scope, SnapshotId, input)!;
        Assert.Empty(FourRealityDriftAnalyzer.Analyze(new()
        {
            CurrentSnapshot = input, ResourceCoverage = observer,
            SourcePaths = [new() { PathId = pathId, PathKind = PathKind.Privilege }],
            HopsByPathId = new Dictionary<Guid, IReadOnlyList<SecurityEvidencePathHopRecord>> { [pathId] = [new() { CloudResourceId = cloudId }] },
            // Explicit historical private posture supplies an independently known comparison.
            PriorPropertiesByCloudResourceId = new Dictionary<Guid, IReadOnlyDictionary<string, string>>
            {
                [cloudId] = new Dictionary<string, string> { ["publicNetworkAccess"] = "Disabled" },
            },
        }));
        (bool hasGap, ResourceAnalysisCoverageDetail? coverageDetail) = observer.Assess(CancellationToken.None);
        Assert.NotNull(coverageDetail);
        Assert.True(coverageDetail.Rows.Count >= 2);
        Assert.Equal("evaluated_without_findings", Assert.Single(coverageDetail.Rows, row => row.ResourceId == Id).State);
        Assert.Equal("unknown", Assert.Single(coverageDetail.Rows, row => row.ResourceId == Id + "b").State);
        Assert.Single(input.Relationships);
        Assert.Equal(2, input.Properties.Count);

        var final = SecureNowPathAnalysisCoverage.Evaluate(input.Header, new() { Outcome = "succeeded" },
            new() { State = "succeeded" }, null, true, false, false, false, AsOf.AddMinutes(1), 24, hasGap);

        Assert.False(final.CanAssertAbsence);
        Assert.Equal(AnalysisCoverageStates.Incomplete, final.State);
        Assert.Contains("resource_analysis", final.MissingSources);
    }

    [Fact]
    public void Coverage_flag_is_additive_for_historical_snapshot_json()
    {
        var legacy = new FindingsSnapshot { CreatedUtc = AsOf, GenerationStatus = FindingsSnapshotGenerationStatus.Complete };
        string json = JsonSerializer.Serialize(legacy, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.DoesNotContain("resourceAnalysisCoverageIncomplete", json, StringComparison.Ordinal);
    }

    private static AnalyticalCapabilityRegistry ActualRegistry() => new(
    [
        new(new(AzureInventorySecurityBaselineFindingEngine.CapabilityRelease, typeof(AzureInventorySecurityBaselineFindingEngine).Module.ModuleVersionId),
            AzureInventorySecurityBaselineFindingEngine.DescribeAnalyticalCapability()),
        new(new(FourRealityDriftEngine.CapabilityRelease, typeof(FourRealityDriftEngine).Module.ModuleVersionId),
            FourRealityDriftEngine.DescribeAnalyticalCapability()),
    ]);

    private sealed record Fixture(Binding Pin, Engine Engine, ResourceAnalysisCoverageEvaluator Assessor)
    {
        public static Fixture Create()
        {
            var scope = ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(Scope), SnapshotId);
            var release = new AnalyticalCapability.EngineRelease(new(AnalyticalCapability.Product.ArchLucid, "pilot"), 1);
            var schema = new AnalyticalCapability.EvidenceSchema("active-schema", 1);
            Guid build = new("88888888-8888-4888-8888-888888888888");
            var engine = new Engine(release, CloudProvider.Azure, schema, build);
            var registry = new AnalyticalCapabilityRegistry(
            [
                new(new(release, build), new(AnalyticalCapability.ContractVersion, release, schema,
                    [new(CloudProvider.Azure, Storage, "data", ["settings"], [new(["verified"])], [new("in-scope", true)])])),
            ]);
            return new(new(scope, new string('a', 64)), engine, new(registry));
        }

        public Receipt Receipt(Execution execution, int? findings) => new(Pin, Engine, Id, "data",
            new(new Dictionary<string, bool> { ["in-scope"] = true }, new Dictionary<string, bool> { ["verified"] = true }), execution, findings);

        public Report Assess(Receipt[] receipts, Capture capture = Capture.Complete, Resource[]? resources = null, Engine? engine = null) =>
            Assessor.Assess(Pin, new(Pin, capture, resources ?? [new(Id, Storage)]), engine ?? Engine, receipts);
    }
}
