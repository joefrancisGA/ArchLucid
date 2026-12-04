using ArchLucid.Contracts.Analysis;
using System.Text.Json;

using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed partial class EvidenceContradictionReporterTests
{
    private static DateTimeOffset Instant => new(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Severity_changes_attention_not_factual_authority_or_case_identity()
    {
        var f = new Fixture();
        var low = Assert.IsType<EvidenceContradictionReport>(f.Reporter.Build(f.Query, f.Result,
            FindingSeverity.Info, ConsequenceMateriality.Limited));
        var high = Assert.IsType<EvidenceContradictionReport>(f.Reporter.Build(f.Query, f.Result,
            FindingSeverity.Info, ConsequenceMateriality.Critical));

        Assert.Equal(ContradictionPriority.Monitor, low.Priority);
        Assert.Equal(ContradictionPriority.UrgentReview, high.Priority);
        Assert.Equal(low.SubjectKey, high.SubjectKey);
        Assert.Equal(low.Interpretations.Select(row => row.EvidenceReference),
            high.Interpretations.Select(row => row.EvidenceReference));
        Assert.False(high.CanAssertExposure);
        Assert.False(high.CanAssertAbsence);
        Assert.Contains("human judgment, not deterministic proof", high.ExportNotice, StringComparison.Ordinal);
        Assert.Contains("false / true", high.DiagramAnnotation, StringComparison.Ordinal);
        var finding = EvidenceContradictionReporter.ToAdvisoryFinding(high);
        Assert.Equal(FindingClassification.ChecklistCoverage, finding.Classification);
        Assert.Equal(FindingEnforcementTier.Advisory, finding.EnforcementTier);
        Assert.Contains(high.Status, finding.Rationale, StringComparison.Ordinal);
        Assert.Equal(FindingSeverity.Info, finding.Severity);
    }

    [Fact]
    public void Advisory_review_projection_preserves_both_scoped_receipts_and_omits_raw_fields()
    {
        var f = new Fixture();
        var report = Assert.IsType<EvidenceContradictionReport>(f.Reporter.Build(f.Query, f.Result,
            FindingSeverity.Critical, ConsequenceMateriality.Critical));

        var finding = EvidenceContradictionReporter.ToAdvisoryFinding(report);
        using var json = JsonDocument.Parse(finding.Properties[EvidenceContradictionReporter.ReviewProjectionProperty]);
        var projection = json.RootElement;
        Assert.Equal(1, projection.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(EvidenceContradictionReport.NextStep, projection.GetProperty("nextStep").GetString());
        var observations = projection.GetProperty("observations").EnumerateArray().ToArray();
        Assert.Equal(new[] { "true", "false" }, observations.Select(row => row.GetProperty("value").GetString()));
        Assert.Equal(new[] { "canonical-a", "canonical-b" }, observations.Select(row => row.GetProperty("source").GetString()));
        Assert.Equal(new[] { "canonical-a", "canonical-b" }, observations.Select(row => row.GetProperty("evidenceReference").GetString()));
        Assert.All(observations, row => Assert.Equal(4, row.EnumerateObject().Count()));
        Assert.False(projection.TryGetProperty("binding", out _));
        Assert.False(projection.TryGetProperty("lineage", out _));

        var unsafeReport = report with { Interpretations = [report.Interpretations[0],
            report.Interpretations[1] with { EvidenceReference = "https://fixture.invalid/?secret=fixture" }] };
        var bounded = EvidenceContradictionReporter.ToAdvisoryFinding(unsafeReport);
        Assert.False(bounded.Properties.ContainsKey(EvidenceContradictionReporter.ReviewProjectionProperty));
        Assert.Equal(EvidenceContradictionReport.Unresolved, bounded.Title);
    }

    [Fact]
    public void Unsealed_snapshot_records_an_advisory_only_and_cannot_later_claim_complete_coverage()
    {
        var f = new Fixture();
        var report = Assert.IsType<EvidenceContradictionReport>(f.Reporter.Build(f.Query, f.Result,
            FindingSeverity.Critical, ConsequenceMateriality.Critical));
        var pin = new EvidenceContradictionReporter.EvidencePin(report.Binding, Guid.NewGuid(), Guid.NewGuid());
        var snapshot = new FindingsSnapshot
        {
            FindingsSnapshotId = Guid.NewGuid(),
            RunId = pin.AssessmentId,
            CreatedUtc = Instant.UtcDateTime,
            GenerationStatus = FindingsSnapshotGenerationStatus.Generating,
        };

        Assert.False(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report,
            pin with { AssessmentId = Guid.NewGuid() }));
        Assert.True(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, pin));
        Assert.True(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, pin));
        Assert.Empty(snapshot.Findings);
        Assert.Single(snapshot.ChecklistCoverage);
        snapshot.GenerationStatus = FindingsSnapshotGenerationStatus.Complete;
        Assert.False(AuthorityAnalysisCoverage.Evaluate(snapshot).CanAssertAbsence);
        Assert.False(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, pin));
    }

    [Theory]
    [InlineData("Microsoft.Storage/storageAccounts", "AllowBlobPublicAccess", "data-protection")]
    [InlineData("Microsoft.Sql/servers", "publicNetworkAccess", "network-exposure")]
    public async Task Opposing_Azure_receipts_stay_unresolved_in_persisted_coverage_and_export(
        string resourceType, string property, string dimension)
    {
        var f = new Fixture(resourceType: resourceType, property: property, dimension: dimension);
        var workflow = new EvidenceContradictionWorkflow(
            new ScopedEvidenceReconciler(new EvidenceValidationPipeline(), f.Authority, new FakeTimeProvider(Instant)), f.Reporter);
        var pin = new EvidenceContradictionReporter.EvidencePin(f.Query.AuthorizedBinding, Guid.NewGuid(),
            f.Query.AuthorizedBinding.Scope.SnapshotId);
        var snapshot = new FindingsSnapshot
        {
            FindingsSnapshotId = Guid.NewGuid(),
            RunId = pin.AssessmentId,
            CreatedUtc = Instant.UtcDateTime,
            GenerationStatus = FindingsSnapshotGenerationStatus.Generating,
        };
        f.Repository.Setup(repository => repository.ObserveAsync(f.Query.AuthorizedBinding.Scope.Project,
            It.IsAny<CoverageEngineeringSignal>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var assessment = await workflow.AssessAsync(new(f.Query, Reconciliation.Mode.Current), f.Assertions,
            FindingSeverity.Critical, ConsequenceMateriality.Significant, pin);
        var report = Assert.IsType<EvidenceContradictionReport>(assessment.Report);
        Assert.Equal(Reconciliation.Outcome.Inconclusive, assessment.Reconciliation.Outcome);
        var authority = f.Authority.Assess(f.Query, assessment.Reconciliation.Original.Observations
            .Select(observation => observation.Canonical).OfType<EvidenceAuthority.EvidenceReceipt>().ToArray());
        Assert.Equal(EvidenceAuthority.Reason.EqualPrecedenceDisagreement, authority.Reason);
        Assert.Null(assessment.Reconciliation.SupportedValue);
        Assert.Equal("false / true", report.AlternativesText);
        Assert.False(report.CanAssertExposure);
        Assert.False(report.CanAssertAbsence);
        Assert.True(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, pin));
        Assert.True(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, pin));
        snapshot.GenerationStatus = FindingsSnapshotGenerationStatus.Complete;

        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var persisted = JsonSerializer.Deserialize<FindingsSnapshot>(JsonSerializer.Serialize(snapshot, json), json)!;
        Assert.Empty(persisted.Findings);
        Assert.Single(persisted.ChecklistCoverage);
        // Header-only query projections may not load the checklist. The coverage marker still blocks authority.
        persisted.ChecklistCoverage.Clear();
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(persisted));
        var api = RunFindingCoverageProjection.Build(persisted).Summary!.AnalysisCoverage!;
        Assert.Contains("unresolved_evidence_conflict", api.ReasonCodes);
        Assert.False(api.CanAssertAbsence);
        var detail = Assert.IsType<ArchLucid.Contracts.Analysis.ResourceAnalysisCoverageDetail>(api.ResourceCoverage);
        var row = Assert.Single(detail.Rows);
        Assert.Equal("unresolved_evidence_conflict", row.Reason);
        Assert.Equal(resourceType, row.ResourceType);
        Assert.Equal(property, row.Dimension, ignoreCase: true);
        Assert.Null(row.FindingCount);
        Assert.Equal(1, detail.Counts["partial"]);

        var diagram = new InfraEvidenceMermaidPreviewResponse
        {
            SnapshotId = f.Query.AuthorizedBinding.Scope.SnapshotId,
            ResourceCoverage = detail,
        };
        using var payload = JsonDocument.Parse(JsonSerializer.Serialize(diagram, json));
        Assert.Equal("unresolved_evidence_conflict",
            payload.RootElement.GetProperty("resourceCoverage").GetProperty("rows")[0].GetProperty("reason").GetString());
        string exported = AnalysisCoverageCopy.Explain(api);
        Assert.Contains("unresolved evidence conflict", exported, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("absence of findings cannot be established", exported, StringComparison.OrdinalIgnoreCase);
        f.Repository.Verify(repository => repository.ObserveAsync(f.Query.AuthorizedBinding.Scope.Project,
            It.Is<CoverageEngineeringSignal>(signal => signal.AssessmentId == pin.AssessmentId
                && signal.EvidenceArtifactId == pin.EvidenceArtifactId), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Sql_conflict_survives_a_full_visibility_budget_and_header_only_read()
    {
        var f = new Fixture(resourceType: "Microsoft.Sql/servers", property: "publicNetworkAccess",
            dimension: "network-exposure");
        var report = Assert.IsType<EvidenceContradictionReport>(f.Reporter.Build(f.Query, f.Result,
            FindingSeverity.Critical, ConsequenceMateriality.Critical));
        var run = Guid.NewGuid();
        var inventory = report.Binding.Scope.SnapshotId;
        var pin = new EvidenceContradictionReporter.EvidencePin(report.Binding, run, inventory);
        var cap = ResourceAnalysisCoverageProjection.MaximumVisibleRows;
        var state = AnalysisCoverageStates.Complete;
        var rows = Enumerable.Range(0, cap).Select(index =>
            new ResourceAnalysisCoverageRow($"other-{index}", "Unrelated", "fixture", "network",
                state, "evaluated", 0, null, null)).ToArray();
        var snapshot = new FindingsSnapshot
        {
            RunId = run, FindingsSnapshotId = Guid.NewGuid(), CreatedUtc = Instant.UtcDateTime,
            GenerationStatus = FindingsSnapshotGenerationStatus.Generating,
            ResourceCoverage = new(ResourceAnalysisCoverageProjection.Schema, state, inventory,
                new Dictionary<string, int> { [state] = cap + 3 }, 3, rows),
        };

        Assert.True(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, pin));
        Assert.True(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, pin));
        snapshot.GenerationStatus = FindingsSnapshotGenerationStatus.Complete;
        var restored = JsonSerializer.Deserialize<FindingsSnapshot>(JsonSerializer.Serialize(snapshot))!;
        restored.ChecklistCoverage.Clear();
        var coverage = RunFindingCoverageProjection.Build(restored).Summary!;
        var detail = Assert.IsType<ResourceAnalysisCoverageDetail>(coverage.AnalysisCoverage!.ResourceCoverage);
        Assert.Equal(4, detail.OmittedRows);
        Assert.Equal(cap, detail.Rows.Count);
        Assert.Equal(1, detail.Counts[AnalysisCoverageStates.Partial]);
        Assert.Equal(cap + 3, detail.Counts[state]);
        var conflict = Assert.Single(detail.Rows,
            row => row.Reason == EvidenceContradictionReporter.UnresolvedEvidenceConflictReason);
        Assert.Equal("Microsoft.Sql/servers", conflict.ResourceType);
        Assert.Null(conflict.FindingCount);
        Assert.True(coverage.HasCommitBlockingFailures);
        Assert.False(coverage.AnalysisCoverage.CanAssertAbsence);
        Assert.Contains("unresolved evidence conflict", AnalysisCoverageCopy.Explain(coverage.AnalysisCoverage),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Material_incomplete_recheck_routes_only_a_scoped_opaque_signal()
    {
        var f = new Fixture();
        var pin = new EvidenceContradictionReporter.EvidencePin(f.Query.AuthorizedBinding, Guid.NewGuid(), Guid.NewGuid());
        CoverageEngineeringSignal? sent = null;
        f.Repository.Setup(repository => repository.ObserveAsync(f.Query.AuthorizedBinding.Scope.Project,
                It.IsAny<CoverageEngineeringSignal>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectScopeKey, CoverageEngineeringSignal, CancellationToken>((_, signal, _) => sent = signal)
            .Returns(Task.CompletedTask);

        await f.Reporter.RouteAsync(f.Query, f.Result, FindingSeverity.Warning, ConsequenceMateriality.Significant,
            pin, CancellationToken.None);

        var signal = Assert.IsType<CoverageEngineeringSignal>(sent);
        Assert.Equal(2, signal.TriageSeverity);
        Assert.Equal(pin.AssessmentId, signal.AssessmentId);
        Assert.Equal(pin.EvidenceArtifactId, signal.EvidenceArtifactId);
        Assert.True(CoverageEngineeringSignalPolicy.ValidSignalFamily(signal));
        Assert.DoesNotContain("receipt", signal.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Null(signal.EvaluatedDimension);
    }

    [Fact]
    public async Task Nonmaterial_wrong_snapshot_and_authoritatively_settled_results_do_not_route()
    {
        var f = new Fixture();
        var pin = new EvidenceContradictionReporter.EvidencePin(f.Query.AuthorizedBinding, Guid.NewGuid(), Guid.NewGuid());
        var otherPin = pin with { Binding = pin.Binding with { EvidenceFingerprint = new string('b', 64) } };

        await f.Reporter.RouteAsync(f.Query, f.Result, FindingSeverity.Info, ConsequenceMateriality.Unknown, pin, default);
        await f.Reporter.RouteAsync(f.Query, f.Result, FindingSeverity.Critical, ConsequenceMateriality.Critical, otherPin, default);
        await f.Reporter.RouteAsync(f.Query, f.Result with { Outcome = Reconciliation.Outcome.Resolved, SupportedValue = "false" },
            FindingSeverity.Critical, ConsequenceMateriality.Critical, pin, default);

        f.Repository.VerifyNoOtherCalls();
    }

    [Fact]
    public void Foreign_scope_and_nonoverlapping_time_are_not_reported_even_with_high_priority()
    {
        var f = new Fixture();
        var foreign = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var other = f.Query with
        {
            AuthorizedBinding = f.Query.AuthorizedBinding with
            {
                Scope = ProjectSnapshotScopeKey.Create(foreign, f.Query.AuthorizedBinding.Scope.SnapshotId),
            },
        };

        Assert.Null(f.Reporter.Build(other, f.Result, FindingSeverity.Critical, ConsequenceMateriality.Critical));
        Assert.Null(f.Reporter.Build(f.Query with { AsOf = Instant.AddMinutes(2) }, f.Result,
            FindingSeverity.Critical, ConsequenceMateriality.Critical));
    }

    [Fact]
    public async Task Historical_workflow_returns_the_report_without_escalating()
    {
        var f = new Fixture();
        var authority = new EvidenceAuthorityRegistry(new AnalyticalCapabilityRegistry([]), 1, []);
        var workflow = new EvidenceContradictionWorkflow(
            new ScopedEvidenceReconciler(new EvidenceValidationPipeline(), authority, new FakeTimeProvider(Instant)), f.Reporter);
        var pin = new EvidenceContradictionReporter.EvidencePin(f.Query.AuthorizedBinding, Guid.NewGuid(), Guid.NewGuid());

        var result = await workflow.AssessAsync(new(f.Query, Reconciliation.Mode.Historical), f.Assertions,
            FindingSeverity.Critical, ConsequenceMateriality.Significant, pin);

        Assert.Equal(Reconciliation.Outcome.Inconclusive, result.Reconciliation.Outcome);
        Assert.NotNull(result.Report);
        f.Repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Pinned_read_retains_both_receipts_and_only_adds_the_case_for_an_authorized_reviewer()
    {
        var f = new Fixture();
        var workflow = new EvidenceContradictionWorkflow(
            new ScopedEvidenceReconciler(new EvidenceValidationPipeline(), f.Authority, new FakeTimeProvider(Instant)), f.Reporter);
        var pin = new EvidenceContradictionReporter.EvidencePin(f.Query.AuthorizedBinding, Guid.NewGuid(), Guid.NewGuid());
        var assessment = await workflow.AssessPinnedAsync(new(f.Query, Reconciliation.Mode.Historical), f.Assertions,
            FindingSeverity.Info, ConsequenceMateriality.Significant, pin);
        var pinned = Assert.IsType<PinnedEvidenceContradiction>(assessment.Pinned);
        var report = Assert.IsType<EvidenceContradictionReport>(assessment.Report);

        var limited = Assert.IsType<PinnedEvidenceContradictionReview>(
            await f.Reporter.ReadPinnedReviewAsync(pinned, pin, reviewerMayReadEngineeringCases: false, default));
        Assert.Null(limited.ReviewCaseId);
        Assert.Equal(pin.AssessmentId, limited.AssessmentId);
        Assert.Equal(pin.EvidenceArtifactId, limited.EvidenceArtifactId);
        Assert.Equal(["canonical-a", "canonical-b"], limited.Observations.Select(row => row.EvidenceReference));
        Assert.Equal(["true", "false"], limited.Observations.Select(row => row.Value));
        Assert.Equal(report.Interpretations.Select(row => (row.Provenance, row.ObservedAt, row.From, row.Until)),
            limited.Observations.Select(row => (row.Provenance, row.ObservedAt, row.AppliesFrom, row.AppliesUntil)));
        f.Repository.VerifyNoOtherCalls();

        f.Repository.Setup(r => r.FindOpenContradictionCaseIdAsync(pin.Binding.Scope.Project, report.SubjectKey,
            report.Product, pin.AssessmentId, pin.EvidenceArtifactId, default)).ReturnsAsync((Guid?)null);
        var unlinked = Assert.IsType<PinnedEvidenceContradictionReview>(
            await f.Reporter.ReadPinnedReviewAsync(pinned, pin, reviewerMayReadEngineeringCases: true, default));
        Assert.Null(unlinked.ReviewCaseId);

        var caseId = Guid.NewGuid();
        f.Repository.Setup(r => r.FindOpenContradictionCaseIdAsync(pin.Binding.Scope.Project, report.SubjectKey,
            report.Product, pin.AssessmentId, pin.EvidenceArtifactId, default)).ReturnsAsync(caseId);
        var linked = Assert.IsType<PinnedEvidenceContradictionReview>(
            await f.Reporter.ReadPinnedReviewAsync(pinned, pin, reviewerMayReadEngineeringCases: true, default));
        Assert.Equal(unlinked with { ReviewCaseId = caseId }, linked);
        f.Repository.Verify(r => r.FindOpenContradictionCaseIdAsync(pin.Binding.Scope.Project, report.SubjectKey,
            report.Product, pin.AssessmentId, pin.EvidenceArtifactId, default), Times.Exactly(2));
        f.Repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Mismatched_assessment_artifact_scope_or_digest_never_releases_receipts_or_reads_cases()
    {
        var f = new Fixture();
        var report = Assert.IsType<EvidenceContradictionReport>(f.Reporter.Build(f.Query, f.Result,
            FindingSeverity.Critical, ConsequenceMateriality.Critical));
        var pin = new EvidenceContradictionReporter.EvidencePin(report.Binding, Guid.NewGuid(), Guid.NewGuid());
        var pinned = Assert.IsType<PinnedEvidenceContradiction>(PinnedEvidenceContradiction.Create(report, pin));
        var scope = pin.Binding.Scope.Project;
        var otherScopes = new[]
        {
            ProjectScopeKey.Create(Guid.NewGuid(), scope.WorkspaceId, scope.ProjectId),
            ProjectScopeKey.Create(scope.TenantId, Guid.NewGuid(), scope.ProjectId),
            ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid()),
        };
        EvidenceContradictionReporter.EvidencePin[] mismatches =
        [
            pin with { AssessmentId = Guid.NewGuid() },
            pin with { EvidenceArtifactId = Guid.NewGuid() },
            pin with { Binding = pin.Binding with { EvidenceFingerprint = new string('b', 64) } },
            pin with { Binding = pin.Binding with { Scope = ProjectSnapshotScopeKey.Create(scope, Guid.NewGuid()) } },
            ..otherScopes.Select(other => pin with
            {
                Binding = pin.Binding with { Scope = ProjectSnapshotScopeKey.Create(other, pin.Binding.Scope.SnapshotId) },
            }),
        ];
        foreach (var mismatch in mismatches)
            Assert.Null(await f.Reporter.ReadPinnedReviewAsync(pinned, mismatch, reviewerMayReadEngineeringCases: true, default));

        var collision = report with
        {
            Interpretations = report.Interpretations.Select(row => row with { EvidenceReference = "same-receipt" }).ToArray(),
        };
        Assert.Null(PinnedEvidenceContradiction.Create(collision, pin));

        var rawReferences = report with
        {
            Interpretations = report.Interpretations.Select(row => row with
            {
                EvidenceReference = $"https://storage.example/{row.EvidenceReference}",
            }).ToArray(),
        };
        Assert.Null(PinnedEvidenceContradiction.Create(rawReferences, pin));
        f.Repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(AnalyticalCapability.Product.ArchLucid, "authority")]
    [InlineData(AnalyticalCapability.Product.SecureNow, "securenow")]
    public async Task Retained_receipts_bind_the_exact_assessment_before_case_routing_and_reject_changed_bytes(
        AnalyticalCapability.Product product, string productKey)
    {
        var f = new Fixture(product);
        var pin = new EvidenceContradictionReporter.EvidencePin(f.Query.AuthorizedBinding, Guid.NewGuid(), Guid.NewGuid());
        Dictionary<string, string> storage = [];
        Mock<IArtifactBlobStore> blobs = new(MockBehavior.Strict);
        blobs.SetupGet(b => b.CanWrite).Returns(true);
        blobs.Setup(b => b.TryGetExistingUriAsync("artifact-contents", It.IsAny<string>(), CancellationToken.None))
            .ReturnsAsync((string _, string key, CancellationToken _) => storage.ContainsKey(key) ? key : null);
        blobs.Setup(b => b.WriteAsync("artifact-contents", It.IsAny<string>(), It.IsAny<string>(), CancellationToken.None))
            .ReturnsAsync((string _, string key, string json, CancellationToken _) =>
            {
                storage.Add(key, json);
                return key;
            });
        blobs.Setup(b => b.ReadAsync(It.IsAny<string>(), CancellationToken.None))
            .ReturnsAsync((string key, CancellationToken _) => storage.GetValueOrDefault(key));
        var artifact = new EvidenceContradictionArtifact(blobs.Object, NullLogger<EvidenceContradictionArtifact>.Instance);
        var workflow = new EvidenceContradictionWorkflow(
            new ScopedEvidenceReconciler(new EvidenceValidationPipeline(), f.Authority, new FakeTimeProvider(Instant)), f.Reporter, artifact);
        f.Repository.Setup(r => r.ObserveAsync(pin.Binding.Scope.Project, It.Is<CoverageEngineeringSignal>(signal =>
                signal.Product == productKey && signal.AssessmentId == pin.AssessmentId
                && signal.EvidenceArtifactId == pin.EvidenceArtifactId), CancellationToken.None))
            .Callback(() => Assert.Single(storage)).Returns(Task.CompletedTask);

        var assessment = await workflow.AssessAndRetainAsync(new(f.Query, Reconciliation.Mode.Current), f.Assertions,
            FindingSeverity.Error, ConsequenceMateriality.Significant, pin);
        Assert.NotNull(assessment.RecordedDigest);
        var retained = Assert.Single(storage);
        Assert.Contains(pin.AssessmentId.ToString("N"), retained.Key, StringComparison.Ordinal);
        Assert.Contains(pin.EvidenceArtifactId.ToString("N"), retained.Key, StringComparison.Ordinal);
        Assert.DoesNotContain("lineage", retained.Value, StringComparison.OrdinalIgnoreCase);
        var caseId = Guid.NewGuid();
        var report = Assert.IsType<EvidenceContradictionReport>(assessment.Report);
        f.Repository.Setup(r => r.FindOpenContradictionCaseIdAsync(pin.Binding.Scope.Project, report.SubjectKey,
            productKey, pin.AssessmentId, pin.EvidenceArtifactId, CancellationToken.None)).ReturnsAsync(caseId);
        var read = Assert.IsType<PinnedEvidenceContradictionReview>(
            await workflow.ReadRetainedReviewAsync(pin, assessment.RecordedDigest, reviewerMayReadEngineeringCases: true, default));
        Assert.Equal(caseId, read.ReviewCaseId);
        Assert.Equal(new[] { "canonical-a", "canonical-b" }, read.Observations.Select(row => row.EvidenceReference));
        Assert.Equal(EvidenceContradictionReport.Unresolved, read.Status);

        var otherFingerprint = pin with { Binding = pin.Binding with { EvidenceFingerprint = new string('b', 64) } };
        Assert.Null(await workflow.ReadRetainedReviewAsync(otherFingerprint, assessment.RecordedDigest, true, default));
        var otherAssessment = pin with { AssessmentId = Guid.NewGuid() };
        storage.Add(retained.Key.Replace(pin.AssessmentId.ToString("N"), otherAssessment.AssessmentId.ToString("N"),
            StringComparison.Ordinal), retained.Value);
        Assert.Null(await workflow.ReadRetainedReviewAsync(otherAssessment, assessment.RecordedDigest, true, default));
        storage[retained.Key] = retained.Value + " ";
        Assert.Null(await workflow.ReadRetainedReviewAsync(pin, assessment.RecordedDigest, true, default));
        f.Repository.Verify(r => r.ObserveAsync(pin.Binding.Scope.Project, It.IsAny<CoverageEngineeringSignal>(),
            CancellationToken.None), Times.Once);
        f.Repository.Verify(r => r.FindOpenContradictionCaseIdAsync(pin.Binding.Scope.Project, report.SubjectKey,
            productKey, pin.AssessmentId, pin.EvidenceArtifactId, CancellationToken.None), Times.Once);
        f.Repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Historical_or_unretained_evidence_does_not_route_a_case()
    {
        var f = new Fixture();
        var pin = new EvidenceContradictionReporter.EvidencePin(f.Query.AuthorizedBinding, Guid.NewGuid(), Guid.NewGuid());
        Mock<IArtifactBlobStore> blobs = new(MockBehavior.Strict);
        var artifact = new EvidenceContradictionArtifact(blobs.Object, NullLogger<EvidenceContradictionArtifact>.Instance);
        var workflow = new EvidenceContradictionWorkflow(
            new ScopedEvidenceReconciler(new EvidenceValidationPipeline(), f.Authority, new FakeTimeProvider(Instant)), f.Reporter, artifact);

        var historical = await workflow.AssessAndRetainAsync(new(f.Query, Reconciliation.Mode.Historical), f.Assertions,
            FindingSeverity.Error, ConsequenceMateriality.Significant, pin);
        Assert.NotNull(historical.Report);
        Assert.Null(historical.RecordedDigest);
        blobs.VerifyNoOtherCalls();

        blobs.SetupGet(b => b.CanWrite).Returns(false);
        var disabled = await workflow.AssessAndRetainAsync(new(f.Query, Reconciliation.Mode.Current), f.Assertions,
            FindingSeverity.Error, ConsequenceMateriality.Significant, pin);
        Assert.NotNull(disabled.Report);
        Assert.Null(disabled.RecordedDigest);
        f.Repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("unresolved")]
    [InlineData("expert_judgment")]
    public void Human_review_requires_an_evidence_anchor_and_cannot_grant_deterministic_proof(string code)
    {
        var caseRow = new CoverageEngineeringCase
        {
            Status = "triaged",
            Dimension = CoverageEngineeringSignalPolicy.ContradictionDimension,
            OwnerId = "owner",
            VerifiedAssessmentId = Guid.NewGuid(),
            VerifiedRevision = 2,
            GapRevision = 1,
            VerifiedDimension = "something",
        };
        var review = new CoverageEngineeringReview(null, code, null, Guid.NewGuid(), "Compared both receipts.");
        Assert.True(CoverageEngineeringReviewPolicy.CanRecord(caseRow, "reviewer", review));
        Assert.True(CoverageEngineeringReviewPolicy.RequiresLinkedAssessment(caseRow, review));
        Assert.False(CoverageEngineeringReviewPolicy.CanRecord(caseRow, "reviewer", review with { ProofAssessmentId = null }));
        Assert.False(CoverageEngineeringReviewPolicy.CanRecord(caseRow, "reviewer", review with { Rationale = null }));
        Assert.False(CoverageEngineeringReviewPolicy.CanRecord(caseRow, "reviewer", review with
        {
            Code = "support_verified",
            FixtureDigest = new string('a', 64),
            ProofAssessmentId = caseRow.VerifiedAssessmentId,
        }));
    }

    private sealed class Fixture
    {
        public EvidenceAuthority.Query Query { get; }
        public EvidenceAuthorityRegistry Authority { get; }
        public Reconciliation.Result Result { get; }
        public IReadOnlyList<Reconciliation.VersionedAssertion> Assertions { get; }
        public Mock<ICoverageEngineeringRepository> Repository { get; } = new(MockBehavior.Strict);
        public EvidenceContradictionReporter Reporter { get; }

        public Fixture(AnalyticalCapability.Product product = AnalyticalCapability.Product.ArchLucid,
            string resourceType = "Microsoft.Storage/storageAccounts", string property = "AllowBlobPublicAccess",
            string dimension = "data-protection")
        {
            var scope = ProjectSnapshotScopeKey.Create(
                ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
            var binding = new ResourceAnalysisCoverage.Binding(scope, new string('a', 64));
            var resource = Guid.NewGuid();
            var claim = new EvidenceAuthority.Claim(CloudProvider.Azure, resourceType, property,
                EvidenceAuthority.AssertionState.Observed, EvidenceAuthority.EvidencePlane.ControlPlane);
            var release = new AnalyticalCapability.EngineRelease(new(product, "inventory"), 1);
            var schema = new AnalyticalCapability.EvidenceSchema("inventory", 1);
            var deployment = new AnalyticalCapability.Deployment(release, Guid.NewGuid());
            var registry = new AnalyticalCapabilityRegistry(
                [new(deployment, new(AnalyticalCapability.ContractVersion, release, schema,
                    [new(claim.Provider, claim.ResourceType, dimension, [claim.Property],
                        [new(["captured"])], [])]))]);
            Authority = new(registry, 1, new[] { "canonical-a", "canonical-b" }
                .Select(source => new EvidenceAuthority.SourceRule(claim, source, schema, ProvenanceKind.ObservedFact,
                    1, Instant.AddDays(-1), null, TimeSpan.FromHours(1))));
            Query = new(1, binding, resource, claim, Instant,
                new(release, claim.Provider, claim.ResourceType, dimension, schema, deployment.ModuleBuildId),
                new(binding, resource, new(new Dictionary<string, bool>(), new Dictionary<string, bool> { ["captured"] = true })));
            Reporter = new(Repository.Object);

            Assertions = [new(Row("canonical-a", "true"), "v1"), new(Row("canonical-b", "false"), "v1")];
            var original = new EvidenceValidationPipeline().DetectContradictions(binding,
                Assertions.Select(row => row.Assertion).ToArray());
            Result = new(Reconciliation.Outcome.Inconclusive, Reconciliation.Reason.RetryBudgetExhausted,
                Instant, null, original, [], ["unscoped-narrative-must-not-be-forwarded"]);

            ScopedEvidenceAssertions.Assertion Row(string source, string value) => new(binding, resource, "scoped",
                claim, source, schema, ProvenanceKind.ObservedFact, source, [],
                new(ScopedEvidenceAssertions.ValueKind.Boolean, value), true, true, AnalyticalCapability.EvidenceStatus.Complete,
                Instant.AddSeconds(-2), Instant.AddSeconds(-2), Instant.AddSeconds(30));
        }
    }
}
