using System.Security.Claims;
using System.Text.Json;

using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed partial class EvidenceContradictionReporterTests
{
    [Theory]
    [InlineData(AnalyticalCapability.Product.ArchLucid, "authority")]
    [InlineData(AnalyticalCapability.Product.SecureNow, "securenow")]
    public async Task Staging_publisher_retains_exact_binding_and_discloses_case_only_to_authorized_reviewer(
        AnalyticalCapability.Product product, string productKey)
    {
        var fixture = new Fixture(product);
        var pin = new EvidenceContradictionReporter.EvidencePin(fixture.Query.AuthorizedBinding, Guid.NewGuid(), Guid.NewGuid());
        var project = pin.Binding.Scope.Project;
        var scoping = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scoping.Setup(x => x.GetCurrentScope()).Returns(new ScopeContext
        {
            TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId,
        });

        var folder = Directory.CreateTempSubdirectory("fnd115-staging-");
        // Full Suite=Core parallel runs can starve local blob I/O; keep fail-closed cancellation but allow headroom.
        using var budget = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        try
        {
            var owner = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "staging-reviewer")], "test"));
            var reader = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "staging-reader")], "test"));
            var authorization = new Mock<IAuthorizationService>(MockBehavior.Strict);
            authorization.Setup(x => x.AuthorizeAsync(owner, null, ArchLucidPolicies.AdminAuthority))
                .ReturnsAsync(AuthorizationResult.Success());
            authorization.Setup(x => x.AuthorizeAsync(reader, null, ArchLucidPolicies.AdminAuthority))
                .ReturnsAsync(AuthorizationResult.Failed());

            StagingPublisher NewPublisher() => new(new LocalFileArtifactBlobStore(folder.FullName, scoping.Object),
                fixture, authorization.Object);

            fixture.Repository.Setup(r => r.ObserveAsync(project, It.Is<CoverageEngineeringSignal>(signal =>
                signal.Product == productKey && signal.AssessmentId == pin.AssessmentId
                && signal.EvidenceArtifactId == pin.EvidenceArtifactId), budget.Token))
                .Returns(Task.CompletedTask);

            var report = await NewPublisher().PublishAsync(pin, budget.Token);
            Assert.Equal(EvidenceContradictionReport.Unresolved, report.Status);

            // Reopen the same disk store using fresh workflow objects.
            var staged = NewPublisher();
            var ordinary = await staged.ReadAsync(pin, reader, budget.Token);
            Assert.NotNull(ordinary.Review);
            Assert.Equal(new[] { "canonical-a", "canonical-b" }, ordinary.Review.Observations.Select(row => row.EvidenceReference));
            Assert.Null(ordinary.Review.ReviewCaseId);
            Assert.Null(ordinary.CaseLink);

            var unrelated = pin with { EvidenceArtifactId = Guid.NewGuid() };
            var different = await staged.ReadAsync(unrelated, owner, budget.Token);
            Assert.Null(different.Review);
            Assert.Null(different.CaseLink);

            Guid caseId = Guid.NewGuid();
            fixture.Repository.Setup(r => r.FindOpenContradictionCaseIdAsync(project, report.SubjectKey,
                productKey, pin.AssessmentId, pin.EvidenceArtifactId, budget.Token)).ReturnsAsync(caseId);
            var permitted = await staged.ReadAsync(pin, owner, budget.Token);
            Assert.NotNull(permitted.Review);
            Assert.Equal(pin.AssessmentId, permitted.Review.AssessmentId);
            Assert.Equal(pin.EvidenceArtifactId, permitted.Review.EvidenceArtifactId);
            Assert.Equal(caseId, permitted.Review.ReviewCaseId);
            Assert.Equal($"/v1/internal/engineering/coverage-gaps/{caseId:D}/impacts", permitted.CaseLink);
            fixture.Repository.Verify(r => r.ObserveAsync(project, It.IsAny<CoverageEngineeringSignal>(), budget.Token), Times.Once);
            fixture.Repository.Verify(r => r.FindOpenContradictionCaseIdAsync(project, report.SubjectKey,
                productKey, pin.AssessmentId, pin.EvidenceArtifactId, budget.Token), Times.Once);
            fixture.Repository.VerifyNoOtherCalls();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    // Test-only publisher. The fixture authority independently identifies two synthetic observation sources.
    // No production host registers this publisher or accepts its binding artifacts.
    private sealed class StagingPublisher(IArtifactBlobStore store, Fixture fixture, IAuthorizationService authorization)
    {
        private const string Container = "fnd115-staging-index";
        private readonly EvidenceContradictionWorkflow workflow = new(
            new ScopedEvidenceReconciler(new EvidenceValidationPipeline(), fixture.Authority, new FakeTimeProvider(Instant)),
            fixture.Reporter, new EvidenceContradictionArtifact(store, NullLogger<EvidenceContradictionArtifact>.Instance));

        private sealed record StagingBinding(Guid Tenant, Guid Workspace, Guid Project, Guid Snapshot,
            Guid Assessment, Guid Artifact, string Fingerprint, string Digest);

        internal async Task<EvidenceContradictionReport> PublishAsync(EvidenceContradictionReporter.EvidencePin pin,
            CancellationToken ct)
        {
            var (result, report, digest) = await workflow.AssessAndRetainAsync(new(fixture.Query, Reconciliation.Mode.Current),
                fixture.Assertions, FindingSeverity.Error, ConsequenceMateriality.Significant, pin, ct);
            Assert.Contains(result.Outcome, new[] { Reconciliation.Outcome.Inconclusive, Reconciliation.Outcome.NotTestable });
            var retained = Bind(pin, Assert.IsType<string>(digest));
            await store.WriteAsync(Container, Key(pin), JsonSerializer.Serialize(retained), ct);
            return Assert.IsType<EvidenceContradictionReport>(report);
        }

        internal async Task<(PinnedEvidenceContradictionReview? Review, string? CaseLink)> ReadAsync(
            EvidenceContradictionReporter.EvidencePin pin, ClaimsPrincipal viewer, CancellationToken ct)
        {
            string? uri = await store.TryGetExistingUriAsync(Container, Key(pin), ct);
            string? json = uri is null ? null : await store.ReadAsync(uri, ct);

            if (json is null || JsonSerializer.Deserialize<StagingBinding>(json) is not { } binding
                || Bind(pin, binding.Digest) != binding)
                return (null, null);

            var permission = await authorization.AuthorizeAsync(viewer, null, ArchLucidPolicies.AdminAuthority);
            var review = await workflow.ReadRetainedReviewAsync(pin, binding.Digest, permission.Succeeded, ct);
            return (review, review?.ReviewCaseId is Guid caseId && permission.Succeeded
                ? $"/v1/internal/engineering/coverage-gaps/{caseId:D}/impacts"
                : null);
        }

        private static StagingBinding Bind(EvidenceContradictionReporter.EvidencePin pin, string digest)
        {
            var scope = pin.Binding.Scope;
            return new(scope.TenantId, scope.WorkspaceId, scope.ProjectId, scope.SnapshotId, pin.AssessmentId,
                pin.EvidenceArtifactId, pin.Binding.EvidenceFingerprint, digest);
        }

        private static string Key(EvidenceContradictionReporter.EvidencePin pin)
        {
            var scope = pin.Binding.Scope;
            return $"{scope.WorkspaceId:N}/{scope.ProjectId:N}/{scope.SnapshotId:N}/{pin.AssessmentId:N}/{pin.EvidenceArtifactId:N}.json";
        }
    }
}
