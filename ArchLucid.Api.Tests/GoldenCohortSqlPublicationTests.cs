using System.Data;
using System.Net;

using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.ArchitectureIntelligence.Stages;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Application.Runs.Orchestration.Pipeline.Stages;
using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Core.GoldenCorpus;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.TestSupport;

using Dapper;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "GoldenCohort")]
[Collection("ArchLucidEnvMutation")]
public sealed class GoldenCohortSqlPublicationTests
{
    private const string FindingId = "authority-inline-publication-finding";
    private const string RecommendationTitle = "Shared worker capacity has a single saturation point";
    private static readonly ScopeContext Scope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject,
    };

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sql_create_publishes_the_gated_outputs_once_or_rolls_them_back(bool failAfterWrites)
    {
        RequireSqlServer();

        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using PublicationFactory factory = new(failAfterWrites);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        GoldenCohortItem item = new() { Id = "sql-inline-publication", Title = "Baseline worker capacity" };

        using HttpResponseMessage response = await client.PostArchitectureRequestForTestAsync(
            GoldenCohortArchitectureRequestFactory.FromCohortItem(item), ct);
        string body = await response.Content.ReadAsStringAsync(ct);
        Guid runId = Assert.IsType<Guid>(factory.Input.RunId);
        await using SqlConnection connection = new(factory.SqlConnectionString);
        await connection.OpenAsync(ct);

        if (failAfterWrites)
        {
            Assert.False(response.IsSuccessStatusCode, body);
            Assert.Equal(new StoredRows(1, 1, 1, 1), Assert.IsType<StoredRows>(factory.Abort.ObservedBeforeRollback));
            Assert.Equal(new StoredRows(0, 0, 0, 0), await CountOutputsAsync(connection, null, runId, ct));
            return;
        }

        Assert.True(response.StatusCode == HttpStatusCode.Created, $"Create returned {response.StatusCode}. {body}");
        CreateRunResponseDto payload = await response.ReadJsonForTestAsync<CreateRunResponseDto>(
            IntegrationTestBase.CreateApiJsonOptions(), ct);
        Assert.Equal(runId, Guid.Parse(payload.Run.RunId));
        Assert.Equal(new StoredRows(1, 1, 1, 1), await CountOutputsAsync(connection, null, runId, ct));

        using IServiceScope services = factory.Services.CreateScope();
        IServiceProvider provider = services.ServiceProvider;
        RunRecord header = Assert.IsType<RunRecord>(
            await provider.GetRequiredService<IRunRepository>().GetByIdAsync(Scope, runId, ct));
        Assert.Equal(nameof(ArchitectureRunStatus.Committed), header.LegacyRunStatus);
        Guid findingsId = Assert.IsType<Guid>(header.FindingsSnapshotId);
        FindingsSnapshot findings = Assert.IsType<FindingsSnapshot>(await provider
            .GetRequiredService<IFindingsSnapshotRepository>().GetByIdAsync(Scope, findingsId, ct));
        Assert.Single(findings.Findings, finding => finding.FindingId == FindingId);
        Assert.Equal(header.GraphSnapshotId, findings.GraphSnapshotId);
        var manifest = await provider.GetRequiredService<IGoldenManifestRepository>()
            .GetByIdAsync(Scope, Assert.IsType<Guid>(header.GoldenManifestId), ct);
        Assert.NotNull(manifest);
        Assert.Equal(findingsId, manifest.FindingsSnapshotId);
        Assert.Equal(header.GraphSnapshotId, manifest.GraphSnapshotId);
        Assert.Contains(manifest.UnresolvedIssues.Items, issue => issue.SupportingFindingIds.Contains(FindingId));
        RuleAuditTraceDto trace = Assert.IsType<RuleAuditTraceDto>(await provider.GetRequiredService<IDecisionTraceRepository>()
            .GetByIdAsync(Scope, Assert.IsType<Guid>(header.DecisionTraceId), ct));
        Assert.Equal(findingsId, trace.RuleAudit.FindingsSnapshotId);
        Assert.Equal(header.GraphSnapshotId, trace.RuleAudit.GraphSnapshotId);
        RecommendationRecord recommendation = Assert.Single(await provider.GetRequiredService<IRecommendationRepository>()
            .ListByRunAsync(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, runId, ct));
        Assert.Equal(factory.Input.RecommendationId, recommendation.RecommendationId);
        Assert.Equal(RecommendationTitle, recommendation.Title);
    }

    [SkippableFact]
    public async Task Sql_create_seals_ordinary_findings_when_optional_review_preparation_fails()
    {
        RequireSqlServer();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using PublicationFactory factory = new(failAfterWrites: false, failDuringReview: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        GoldenCohortItem item = new() { Id = "sql-review-fallback", Title = "Baseline worker capacity" };

        using HttpResponseMessage response = await client.PostArchitectureRequestForTestAsync(
            GoldenCohortArchitectureRequestFactory.FromCohortItem(item), ct);
        Assert.True(response.StatusCode == HttpStatusCode.Created,
            $"Create returned {response.StatusCode}. {await response.Content.ReadAsStringAsync(ct)}");
        Assert.True(factory.Input.FailureInjected);
        CreateRunResponseDto payload = await response.ReadJsonForTestAsync<CreateRunResponseDto>(
            IntegrationTestBase.CreateApiJsonOptions(), ct);
        Guid runId = Guid.Parse(payload.Run.RunId);
        Assert.Equal(runId, factory.Input.RunId);

        await using SqlConnection connection = new(factory.SqlConnectionString);
        await connection.OpenAsync(ct);
        Assert.Equal(new StoredRows(1, 1, 0, 0), await CountOutputsAsync(connection, null, runId, ct));
        using IServiceScope services = factory.Services.CreateScope();
        RunRecord header = Assert.IsType<RunRecord>(
            await services.ServiceProvider.GetRequiredService<IRunRepository>().GetByIdAsync(Scope, runId, ct));
        Assert.Equal(nameof(ArchitectureRunStatus.Committed), header.LegacyRunStatus);
        Assert.NotNull(header.GoldenManifestId);
        // Intake already pins a model. Failing optional preparation must leave that model
        // readable and must not publish the separate closed-loop draft.
        ArchitectureKnowledgeModel pinned = Assert.IsAssignableFrom<ArchitectureKnowledgeModel>(await services.ServiceProvider
            .GetRequiredService<IArchitectureKnowledgeModelAccess>().GetForLoadedRunAsync(Scope, header, ct));
        Assert.Equal(pinned.ModelId, header.KnowledgeModelId);
        byte[]? computedHash = KnowledgeModelContentFingerprint.TryComputeContentHashSha256(pinned);
        Assert.NotNull(computedHash);
        Assert.Equal(computedHash, Assert.IsType<byte[]>(header.PinnedKnowledgeModelContentHashSha256));
        string failedDraftId = Assert.IsType<string>(factory.Input.FailedDraftModelId);
        Assert.NotEqual(pinned.ModelId, failedDraftId);
        Assert.Null(await services.ServiceProvider.GetRequiredService<IArchitectureIntelligencePersistence>()
            .GetModelAsync(Scope.TenantId.ToString("D"), failedDraftId, ct));
    }

    private static void RequireSqlServer() =>
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

    private sealed class PublicationFactory(bool failAfterWrites, bool failDuringReview = false) : ArchLucidApiFactory(sqlAuthorityStorage: true)
    {
        internal PublishableReviewInput Input { get; } = new(failDuringReview);
        internal FailAfterPublication Abort { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IClosedLoopRecommendationStage>();
                services.AddSingleton<IClosedLoopRecommendationStage>(Input);
                if (failAfterWrites)
                {
                    services.RemoveAll<IAuthorityPipelineArtifactsStage>();
                    services.AddSingleton<IAuthorityPipelineArtifactsStage>(Abort);
                }
            });
        }
    }

    // Supply deterministic review material just before the real must-not-fail and trust publish gates.
    // The API orchestration, publication paths, SQL repositories and transaction remain real.
    private sealed class PublishableReviewInput(bool failDuringReview) : IClosedLoopRecommendationStage
    {
        internal Guid? RunId { get; private set; }
        internal Guid RecommendationId { get; } = Guid.NewGuid();
        internal bool FailureInjected { get; private set; }
        internal string? FailedDraftModelId { get; private set; }

        public Task ExecuteAsync(ClosedLoopStageContext context, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RunId = Guid.Parse(context.RunId);
            if (failDuringReview)
            {
                FailureInjected = true;
                FailedDraftModelId = context.Model.ModelId;
                throw new IOException("Injected optional review preparation failure.");
            }

            string artifact = Assert.Single(context.StoredArtifactIds);
            context.Interview.IsFramingComplete = true;
            context.Adversarial = new AdversarialReviewResult();
            context.AllFindings = [new SpecialistReviewFinding
            {
                FindingId = FindingId,
                Title = RecommendationTitle,
                Rationale = "The worker shares one capacity pool across all batches.",
                EvidenceArtifactIds = [artifact],
                Severity = "Medium",
                Conclusion = ReviewConclusion.Fail,
                EvidenceCondition = EvidenceCondition.Sufficient,
                EvidenceSupportTier = EvidenceSupportTier.IntegrityVerified,
                Provenance = new ClaimProvenance { Origin = ClaimOrigin.UserAsserted, SupportStatus = SupportStatus.DirectlyEstablished },
            }];
            EvidenceValidationResult assessment = new()
            {
                FindingId = FindingId,
                OverallPassedIntegrity = true,
                SemanticAssessment = SemanticSupportAssessment.Supports,
                SupportTier = EvidenceSupportTier.IntegrityVerified,
            };
            context.ValidationResults = [assessment];
            context.ValidationByFindingId = new(StringComparer.Ordinal) { [FindingId] = assessment };
            context.Recommendations = [new ArchitectureRecommendation
            {
                RecommendationId = RecommendationId.ToString("D"),
                Problem = RecommendationTitle,
                Evidence = "The worker shares one capacity pool across all batches.",
                ProposedChange = "Isolate batch capacity and test saturation recovery.",
                AffectedRequirementOrQualityAttribute = "Reliability",
                Effort = new EffortEstimate { Band = "Medium" },
            }];
            return Task.CompletedTask;
        }
    }

    private sealed class FailAfterPublication : IAuthorityPipelineArtifactsStage
    {
        internal StoredRows? ObservedBeforeRollback { get; private set; }

        public async Task ExecuteAsync(AuthorityPipelineContext context, CancellationToken cancellationToken)
        {
            ObservedBeforeRollback = await CountOutputsAsync(
                context.UnitOfWork.Connection, context.UnitOfWork.Transaction, context.Run.RunId, cancellationToken);
            throw new InvalidOperationException("Injected failure after Authority publication and before artifact sealing.");
        }
    }

    private sealed record StoredRows(int Graphs, int FindingsSnapshots, int PublishedFindings, int Recommendations);

    private static async Task<StoredRows> CountOutputsAsync(
        IDbConnection connection, IDbTransaction? transaction, Guid runId, CancellationToken ct)
    {
        const string sql = """
            SELECT
                (SELECT COUNT(*) FROM dbo.GraphSnapshots WHERE RunId = @RunId) AS Graphs,
                (SELECT COUNT(*) FROM dbo.FindingsSnapshots WHERE RunId = @RunId) AS FindingsSnapshots,
                (SELECT COUNT(*) FROM dbo.FindingRecords f
                    JOIN dbo.FindingsSnapshots s ON s.FindingsSnapshotId = f.FindingsSnapshotId
                    WHERE s.RunId = @RunId AND f.FindingId = @FindingId) AS PublishedFindings,
                (SELECT COUNT(*) FROM dbo.RecommendationRecords WHERE RunId = @RunId) AS Recommendations;
            """;
        return await connection.QuerySingleAsync<StoredRows>(
            new CommandDefinition(sql, new { RunId = runId, FindingId }, transaction, cancellationToken: ct));
    }
}
