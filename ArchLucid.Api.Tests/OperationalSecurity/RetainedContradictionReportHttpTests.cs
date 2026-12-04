using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.ProductLine;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Api.Tests.OperationalSecurity;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class RetainedContradictionReportHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    [Fact]
    public async Task Report_returns_exact_case_only_to_an_authorized_reviewer_of_the_retained_evidence()
    {
        ScopeContext scope = new() { TenantId = ScopeIds.DefaultTenant, WorkspaceId = ScopeIds.DefaultWorkspace, ProjectId = ScopeIds.DefaultProject };
        Guid snapshotId = Guid.NewGuid(), assessment = Guid.NewGuid(), artifact = Guid.NewGuid();
        Guid resource = Guid.NewGuid(), caseId = Guid.NewGuid();
        string subject = new('a', 64);
        var project = scope.ToProjectScopeKey();
        var scopedSnapshot = ProjectSnapshotScopeKey.Create(project, snapshotId);
        var captured = DateTime.UtcNow.AddMinutes(-5);
        AzureInventorySnapshotRecord header = new()
        {
            SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            CapturedUtc = captured, CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            CompletenessScore = 1m, ContentHashSha256 = new byte[32],
        };
        string evidence = SecureNowDependencyInputs.Evidence(header);
        var pin = new EvidenceContradictionReporter.EvidencePin(new ResourceAnalysisCoverage.Binding(scopedSnapshot, evidence), assessment, artifact);
        DateTimeOffset at = new(captured);
        PinnedContradictionObservation[] observations =
        [
            new("true", "source-a", ProvenanceKind.ObservedFact, "obs-a", at, at, at.AddMinutes(10)),
            new("false", "source-b", ProvenanceKind.ObservedFact, "obs-b", at, at, at.AddMinutes(10)),
        ];
        var folder = Directory.CreateTempSubdirectory("fnd115-report-");
        try
        {
            var scopeFixture = new Mock<IScopeContextProvider>(MockBehavior.Strict);
            scopeFixture.Setup(x => x.GetCurrentScope()).Returns(scope);
            var writer = new EvidenceContradictionArtifact(new LocalFileArtifactBlobStore(folder.FullName, scopeFixture.Object),
                NullLogger<EvidenceContradictionArtifact>.Instance);
            async Task<string> RetainForAsync(string product) => Assert.IsType<string>(await writer.TryWriteAsync(
                Assert.IsType<PinnedEvidenceContradiction>(PinnedEvidenceContradiction.FromTrustedEvidence(pin, resource, product,
                    subject, observations)), default));
            var retained = new SecureNowRetainedContradictionReference(assessment, artifact, await RetainForAsync("securenow"));
            string foreignProductDigest = await RetainForAsync("authority");
            const string version = "fixture-input-version";
            var receipt = new SecureNowDependencyReceipt(SecureNowDependencyReceipt.CurrentSchema, snapshotId, evidence, version,
                AnalysisDependencyFingerprint.Digest(Array.Empty<object>())) { ContradictionReview = retained };
            string reference = JsonSerializer.Serialize(receipt);

            Mock<ITenantRepository> tenants = new();
            tenants.Setup(x => x.GetByIdAsync(scope.TenantId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TenantRecord { Id = scope.TenantId, Tier = TenantTier.Standard });
            Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
            snapshots.Setup(x => x.TryGetBySnapshotIdAsync(It.Is<ScopeContext>(s => project.Matches(s.TenantId, s.WorkspaceId, s.ProjectId)),
                    snapshotId, It.IsAny<CancellationToken>())).ReturnsAsync(header);
            Mock<ISecurityEvidencePathRepository> paths = new(MockBehavior.Strict);
            paths.Setup(x => x.ListBySnapshotAsync(scopedSnapshot, It.IsAny<CancellationToken>())).ReturnsAsync([]);
            paths.Setup(x => x.ListWithHopsBySnapshotAsync(scopedSnapshot, It.IsAny<CancellationToken>())).ReturnsAsync([]);
            paths.Setup(x => x.ListHopEdgeTypesBySnapshotAsync(scopedSnapshot, It.IsAny<CancellationToken>())).ReturnsAsync([]);
            Mock<ISecurityEvidencePathRankRepository> ranks = new(MockBehavior.Strict);
            ranks.Setup(x => x.ListBySnapshotAsync(scopedSnapshot, It.IsAny<CancellationToken>())).ReturnsAsync([]);
            Mock<ISecurityEvidencePathSearchCoverageRepository> coverage = new(MockBehavior.Strict);
            coverage.Setup(x => x.ListBySnapshotAsync(It.Is<ScopeContext>(s => project.Matches(s.TenantId, s.WorkspaceId, s.ProjectId)),
                    snapshotId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
            Mock<ISecureNowAnalysisRecoveryJobs> jobs = new(MockBehavior.Strict);
            jobs.Setup(x => x.TryGetAsync(project, snapshotId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SecureNowAnalysisRecoveryJob { SnapshotId = snapshotId, TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId, Outcome = "succeeded", InputVersion = version });
            Mock<IAnalysisRecoveryRepository> checkpoints = new(MockBehavior.Strict);
            checkpoints.Setup(x => x.ReadAsync(new AnalysisRecoveryStageKey(project, "securenow", snapshotId, "job"), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new AnalysisRecoveryClaim { State = "succeeded", InputVersion = version, ResultReference = reference });
            Mock<ICoverageEngineeringRepository> cases = new(MockBehavior.Strict);
            cases.Setup(x => x.FindOpenContradictionCaseIdAsync(project, subject, "securenow", assessment, artifact,
                It.IsAny<CancellationToken>())).ReturnsAsync(caseId);

            using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(tenants.Object);
                services.AddSingleton(snapshots.Object);
                services.AddSingleton(paths.Object);
                services.AddSingleton(ranks.Object);
                services.AddSingleton(coverage.Object);
                services.AddSingleton(jobs.Object);
                services.AddSingleton(checkpoints.Object);
                // This in-memory host stages a committed checkpoint without registering the SQL recovery graph.
                services.AddScoped<AnalysisDependencyConfiguration>();
                services.AddScoped<SecureNowDependencyInputs>();
                services.AddSingleton(cases.Object);
                services.AddScoped<IArtifactBlobStore>(provider =>
                    new LocalFileArtifactBlobStore(folder.FullName, provider.GetRequiredService<IScopeContextProvider>()));
                services.AddSingleton(Mock.Of<ISecurityEvidencePathExplanationRepository>(MockBehavior.Strict));
            }));
            using HttpClient client = host.CreateClient();

            async Task<JsonElement> ReadAsync(string role, bool download = false)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get,
                    $"/v1/operational-security/paths/report?snapshotId={snapshotId:D}&download={(download ? "true" : "false")}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",
                    JwtLocalSigningIntegrationTestTokens.MintBearerJwt(factory.PrivatePemForTests,
                        JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                        role, [role], scope.TenantId, scope.WorkspaceId, scope.ProjectId));
                request.Headers.Add(ProductLineHttpHeaderNames.Header, "security");
                request.Headers.Add("x-tenant-id", scope.TenantId.ToString("D"));
                request.Headers.Add("x-workspace-id", scope.WorkspaceId.ToString("D"));
                request.Headers.Add("x-project-id", scope.ProjectId.ToString("D"));
                using var response = await client.SendAsync(request);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                return json.RootElement.Clone();
            }

            var reader = (await ReadAsync(ArchLucidRoles.Reader)).GetProperty("contradictionReview");
            Assert.Equal(new[] { "obs-a", "obs-b" }, reader.GetProperty("observations").EnumerateArray()
                .Select(row => row.GetProperty("evidenceReference").GetString()));
            Assert.False(reader.TryGetProperty("reviewCaseLink", out _));
            cases.VerifyNoOtherCalls();

            var reviewer = (await ReadAsync(ArchLucidRoles.Admin)).GetProperty("contradictionReview");
            Assert.Equal(assessment, reviewer.GetProperty("assessmentId").GetGuid());
            Assert.Equal(artifact, reviewer.GetProperty("evidenceArtifactId").GetGuid());
            Assert.Equal(EvidenceContradictionReport.Unresolved, reviewer.GetProperty("status").GetString());
            Assert.Equal($"/v1/internal/engineering/coverage-gaps/{caseId:D}/impacts", reviewer.GetProperty("reviewCaseLink").GetString());

            reference = JsonSerializer.Serialize(receipt with { ContradictionReview = retained with { EvidenceArtifactId = Guid.NewGuid() } });
            Assert.False((await ReadAsync(ArchLucidRoles.Admin)).TryGetProperty("contradictionReview", out _));
            reference = JsonSerializer.Serialize(receipt with { ContradictionReview = retained with { Digest = foreignProductDigest } });
            Assert.False((await ReadAsync(ArchLucidRoles.Admin, download: true)).TryGetProperty("contradictionReview", out _));
            cases.Verify(x => x.FindOpenContradictionCaseIdAsync(project, subject, "securenow", assessment, artifact,
                It.IsAny<CancellationToken>()), Times.Once);
            cases.VerifyNoOtherCalls();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
