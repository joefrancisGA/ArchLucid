using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.Tests.InfraEvidence;

public sealed partial class EvidenceContradictionReporterTests
{
    [Fact]
    public async Task Engineering_case_link_query_discloses_path_only_to_authorized_reviewer_with_retained_pin()
    {
        var f = new Fixture();
        var folder = Directory.CreateTempSubdirectory("fnd115-case-link-");
        using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        try
        {
            Guid run = Guid.NewGuid();
            Guid inventory = f.Query.AuthorizedBinding.Scope.SnapshotId;
            var pin = new EvidenceContradictionReporter.EvidencePin(f.Query.AuthorizedBinding, run, inventory);
            var scope = new ScopeContext
            {
                TenantId = pin.Binding.Scope.Project.TenantId,
                WorkspaceId = pin.Binding.Scope.Project.WorkspaceId,
                ProjectId = pin.Binding.Scope.Project.ProjectId,
            };
            var scoping = new Mock<IScopeContextProvider>(MockBehavior.Strict);
            scoping.Setup(provider => provider.GetCurrentScope()).Returns(scope);

            var store = new LocalFileArtifactBlobStore(folder.FullName, scoping.Object);
            var workflow = new EvidenceContradictionWorkflow(
                new ScopedEvidenceReconciler(new EvidenceValidationPipeline(), f.Authority, new FakeTimeProvider(Instant)),
                f.Reporter,
                new EvidenceContradictionArtifact(store, NullLogger<EvidenceContradictionArtifact>.Instance));

            f.Repository.Setup(repository => repository.ObserveAsync(pin.Binding.Scope.Project,
                It.IsAny<CoverageEngineeringSignal>(), budget.Token)).Returns(Task.CompletedTask);

            var assessment = await workflow.AssessAndRetainAsync(new(f.Query, Reconciliation.Mode.Current), f.Assertions,
                FindingSeverity.Error, ConsequenceMateriality.Significant, pin, budget.Token);
            string digest = Assert.IsType<string>(assessment.RecordedDigest);
            var report = Assert.IsType<EvidenceContradictionReport>(assessment.Report);
            var snapshot = new FindingsSnapshot
            {
                FindingsSnapshotId = Guid.NewGuid(),
                RunId = run,
                ContextSnapshotId = Guid.NewGuid(),
                GenerationStatus = FindingsSnapshotGenerationStatus.Generating,
                ResourceCoverage = new(ResourceAnalysisCoverageProjection.Schema, AnalysisCoverageStates.Incomplete, inventory,
                    new Dictionary<string, int>(StringComparer.Ordinal) { ["partial"] = 1 }, 0, []),
            };

            Assert.True(EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, pin, digest));
            Finding note = snapshot.ChecklistCoverage.Single(row =>
                row.FindingType == AuthorityAnalysisCoverage.ScopedContradictionFindingType);

            var detail = new RunDetailDto
            {
                Run = new()
                {
                    RunId = run,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ScopeProjectId = scope.ProjectId,
                },
                FindingsSnapshot = snapshot,
            };

            var query = new EvidenceContradictionEngineeringCaseLinkQuery(workflow);
            var denied = await query.TryGetAsync(scope, reviewerMayReadEngineeringCases: false, detail, note.FindingId, budget.Token);
            Assert.NotNull(denied);
            Assert.Null(denied.ReviewCaseId);
            Assert.Null(denied.EngineeringImpactsPath);

            Guid caseId = Guid.NewGuid();
            f.Repository.Setup(repository => repository.FindOpenContradictionCaseIdAsync(pin.Binding.Scope.Project,
                report.SubjectKey, report.Product, pin.AssessmentId, pin.EvidenceArtifactId, budget.Token))
                .ReturnsAsync(caseId);

            var linked = await query.TryGetAsync(scope, reviewerMayReadEngineeringCases: true, detail, note.FindingId, budget.Token);
            Assert.NotNull(linked);
            Assert.Equal(caseId, linked.ReviewCaseId);
            Assert.Equal($"/v1/internal/engineering/coverage-gaps/{caseId:D}/impacts", linked.EngineeringImpactsPath);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}