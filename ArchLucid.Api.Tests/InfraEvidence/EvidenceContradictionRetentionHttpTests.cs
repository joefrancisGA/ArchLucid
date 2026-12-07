using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Application.Runs.Orchestration.Pipeline.Stages;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;

using IFindingsOrchestrator = ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Moq;

using IFindingsOrchestrator = ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class EvidenceContradictionRetentionHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = ScopeIds.DefaultTenant, WorkspaceId = ScopeIds.DefaultWorkspace, ProjectId = ScopeIds.DefaultProject,
    };

    [Theory]
    [InlineData("exact")]
    [InlineData("stale")]
    [InlineData("wrong-run")]
    [InlineData("wrong-artifact")]
    [InlineData("same-receipt")]
    public async Task Findings_stage_retains_one_exact_contradiction_and_case_link_is_reviewer_only(string variant)
    {
        var project = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId);
        var run = new RunRecord
        {
            RunId = Guid.NewGuid(), TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
            ScopeProjectId = Scope.ProjectId, ContextSnapshotId = Guid.NewGuid(),
        };
        var ledger = new HeldCheckLedger();
        var context = new ContextSnapshot { RunId = run.RunId, SnapshotId = run.ContextSnapshotId!.Value };
        var analysis = new FindingAnalysisContext
        {
            RunId = run.RunId, ContextSnapshotId = context.SnapshotId,
            ContextCanonicalFingerprint = new string('a', 64), HeldCheckLedger = ledger,
        };
        var evidence = EvidenceContradictionRetentionAuthoritySample.TryCreate(
            project, run.RunId, context.SnapshotId, analysis.ContextCanonicalFingerprint)!;
        var source = new ObservationSource(evidence, variant);

        var graph = new GraphSnapshot
        {
            RunId = run.RunId, ContextSnapshotId = context.SnapshotId, GraphSnapshotId = Guid.NewGuid(),
        };
        var pipeline = new AuthorityPipelineContext
        {
            Run = run, Scope = Scope, Request = new ContextIngestionRequest { RunId = run.RunId },
            ContextSnapshot = context, GraphSnapshot = graph, UnitOfWork = Mock.Of<IArchLucidUnitOfWork>(),
            DeferSnapshotsForInlinePublication = true,
        };
        var builders = new Mock<IFindingAnalysisContextBuilder>(MockBehavior.Strict);
        builders.Setup(b => b.BuildForLoadedRunAsync(Scope, run, context, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(analysis);
        // Qualify Core.Persistence.Ports: Api.Tests GlobalUsings also imports Decisioning.Interfaces.
        var findings = new Mock<ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator>(MockBehavior.Strict);
        findings.Setup(f => f.GenerateFindingsSnapshotAsync(run.RunId, context.SnapshotId, graph,
                It.IsAny<CancellationToken>(), analysis))
            .ReturnsAsync(new FindingsSnapshot
            {
                FindingsSnapshotId = Guid.NewGuid(), RunId = run.RunId, ContextSnapshotId = context.SnapshotId,
                GraphSnapshotId = graph.GraphSnapshotId, GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            });

        var runs = new Mock<IRunRepository>();
        runs.Setup(r => r.GetByIdAsync(It.Is<ScopeContext>(s => MatchesScope(s)), run.RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);
        var query = new Mock<IAuthorityQueryService>(MockBehavior.Strict);
        query.Setup(q => q.GetRunDetailAsync(It.Is<ScopeContext>(s => MatchesScope(s)), run.RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new RunDetailDto { Run = run, FindingsSnapshot = pipeline.FindingsSnapshot });

        Guid caseId = Guid.NewGuid();
        List<CoverageEngineeringSignal> routed = [];
        var engineering = new Mock<ICoverageEngineeringRepository>(MockBehavior.Strict);
        engineering.Setup(e => e.ObserveAsync(project, It.IsAny<CoverageEngineeringSignal>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectScopeKey, CoverageEngineeringSignal, CancellationToken>((_, signal, _) => routed.Add(signal))
            .Returns(Task.CompletedTask);
        engineering.Setup(e => e.FindOpenContradictionCaseIdAsync(project, It.IsAny<string>(), "authority",
                run.RunId, context.SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectScopeKey _, string subject, string _, Guid assessment, Guid artifact, CancellationToken _) =>
                routed.Any(s => s.SubjectKey == subject && s.AssessmentId == assessment && s.EvidenceArtifactId == artifact)
                    ? (Guid?)caseId : null);

        DirectoryInfo artifacts = Directory.CreateTempSubdirectory("fnd115-mounted-");
        try
        {
            using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAuthorityContradictionObservationSource>();
                services.AddSingleton<IAuthorityContradictionObservationSource>(source);
                services.Replace(ServiceDescriptor.Singleton(CreateFixtureAuthority(evidence)));
                services.Replace(ServiceDescriptor.Singleton(builders.Object));
                services.Replace(ServiceDescriptor.Singleton<ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator>(findings.Object));

                services.Replace(ServiceDescriptor.Singleton(runs.Object));
                services.Replace(ServiceDescriptor.Singleton(query.Object));
                services.Replace(ServiceDescriptor.Singleton(engineering.Object));
                services.Replace(ServiceDescriptor.Scoped<IArtifactBlobStore>(provider =>
                    new LocalFileArtifactBlobStore(artifacts.FullName, provider.GetRequiredService<IScopeContextProvider>())));
                // No knowledge model is needed to supply the exact, already-ingested context in this fixture.
                services.Replace(ServiceDescriptor.Singleton(Mock.Of<IArchitectureKnowledgeModelAccess>()));
            }));
            using var client = host.CreateClient();

            await using (var services = host.Services.CreateAsyncScope())
            using (AmbientScopeContext.Push(Scope))
            {
                Assert.Same(
                    findings.Object,
                    services.ServiceProvider.GetRequiredService<ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator>());

                await services.ServiceProvider.GetRequiredService<IAuthorityPipelineFindingsStage>()
                    .ExecuteAsync(pipeline, CancellationToken.None);
            }

            findings.Verify(f => f.GenerateFindingsSnapshotAsync(run.RunId, context.SnapshotId, graph,
                It.IsAny<CancellationToken>(), analysis), Times.Once);
            Assert.Equal(1, source.Reads);
            Assert.Empty(ledger.DrainEvidenceContradictionRetentionWork());
            var snapshot = Assert.IsType<FindingsSnapshot>(pipeline.FindingsSnapshot);
            Assert.Equal(FindingsSnapshotGenerationStatus.Complete, snapshot.GenerationStatus);
            Assert.Empty(snapshot.Findings);

            if (variant != "exact")
            {
                Assert.Empty(snapshot.ChecklistCoverage);
                Assert.Empty(routed);
                Assert.Empty(artifacts.GetFiles("*.json", SearchOption.AllDirectories));
                SetRole(ArchLucidRoles.Admin);
                using var missing = await client.GetAsync(Route(run.RunId, "not-retained"));
                Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
                engineering.VerifyNoOtherCalls();
                return;
            }

            var advisory = Assert.Single(snapshot.ChecklistCoverage);
            var signal = Assert.Single(routed);
            Assert.Equal("evidence-authority-unresolved", signal.Reason);
            Assert.Equal(run.RunId, signal.AssessmentId);
            Assert.Equal(context.SnapshotId, signal.EvidenceArtifactId);
            Assert.Single(artifacts.GetFiles("*.json", SearchOption.AllDirectories));
            string route = Route(run.RunId, advisory.FindingId);
            using var anonymous = await client.GetAsync(route);
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

            SetRole(ArchLucidRoles.Reader);
            var reader = await client.GetFromJsonAsync<EvidenceContradictionEngineeringCaseLinkResponse>(route);
            Assert.NotNull(reader);
            Assert.Null(reader.ReviewCaseId);
            Assert.Null(reader.EngineeringImpactsPath);
            engineering.Verify(e => e.FindOpenContradictionCaseIdAsync(
                project, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

            SetRole(ArchLucidRoles.Admin);
            var reviewer = await client.GetFromJsonAsync<EvidenceContradictionEngineeringCaseLinkResponse>(route);
            Assert.NotNull(reviewer);
            Assert.Equal(caseId, reviewer.ReviewCaseId);
            Assert.Equal($"/v1/internal/engineering/coverage-gaps/{caseId:D}/impacts", reviewer.EngineeringImpactsPath);

            engineering.Verify(e => e.ObserveAsync(project, signal, It.IsAny<CancellationToken>()), Times.Once);
            engineering.Verify(e => e.FindOpenContradictionCaseIdAsync(project, signal.SubjectKey, "authority",
                run.RunId, context.SnapshotId, It.IsAny<CancellationToken>()), Times.Once);
            engineering.VerifyNoOtherCalls();

            void SetRole(string role) => client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", factory.MintLocalBearerJwt("FND-115 fixture " + role, [role]));
        }
        finally
        {
            artifacts.Delete(recursive: true);
        }
    }

    private static bool MatchesScope(ScopeContext scope) =>
        scope.TenantId == Scope.TenantId && scope.WorkspaceId == Scope.WorkspaceId && scope.ProjectId == Scope.ProjectId;

    private static string Route(Guid runId, string findingId) =>
        $"/v1/runs/{runId:D}/findings/{Uri.EscapeDataString(findingId)}/evidence-contradiction/engineering-case-link";

    private static EvidenceAuthorityRegistry CreateFixtureAuthority(EvidenceContradictionRetentionWorkItem work)
    {
        var query = work.Request.Authority;
        var capability = query.Capability;
        var schema = capability.ObservedSchema!;
        var capabilities = new AnalyticalCapabilityRegistry(
        [
            new(new(capability.Release, capability.ExpectedModuleBuildId!.Value),
                new(AnalyticalCapability.ContractVersion, capability.Release, schema,
                    [new(query.Claim.Provider, query.Claim.ResourceType, capability.SecurityDimension,
                        [query.Claim.Property], [new(["captured"])], [])])),
        ]);
        return new(capabilities, query.PolicyRevision, work.Evidence.Select(row =>
            new EvidenceAuthority.SourceRule(query.Claim, row.Assertion.Source, schema, row.Assertion.Provenance, 1,
                query.AsOf.AddDays(-1), null, TimeSpan.FromHours(1))).ToArray());
    }

    private sealed class ObservationSource(EvidenceContradictionRetentionWorkItem work, string variant)
        : IAuthorityContradictionObservationSource
    {
        public int Reads { get; private set; }

        public Task<IReadOnlyList<EvidenceContradictionRetentionWorkItem>> ReadAsync(
            EvidenceContradictionReporter.EvidencePin expected, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Assert.Equal(work.Pin, expected);
            Reads++;
            var alternative = work.Evidence[1].Assertion;
            var delivered = variant switch
            {
                "exact" => work,
                "wrong-run" => work with { Pin = work.Pin with { AssessmentId = Guid.NewGuid() } },
                "wrong-artifact" => work with { Pin = work.Pin with { EvidenceArtifactId = Guid.NewGuid() } },
                "stale" => work with
                {
                    Evidence = [work.Evidence[0], work.Evidence[1] with
                        { Assertion = alternative with { ApplicableUntil = work.Request.Authority.AsOf } }],
                },
                "same-receipt" => work with
                {
                    Evidence = [work.Evidence[0], work.Evidence[1] with
                        { Assertion = alternative with { EvidenceReference = work.Evidence[0].Assertion.EvidenceReference } }],
                },
                _ => throw new ArgumentOutOfRangeException(nameof(variant)),
            };
            return Task.FromResult<IReadOnlyList<EvidenceContradictionRetentionWorkItem>>([delivered, delivered]);
        }
    }
}
