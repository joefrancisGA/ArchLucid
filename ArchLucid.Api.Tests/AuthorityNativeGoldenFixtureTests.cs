using System.Net;
using System.Text.Json;

using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Mapping;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

[Collection("ArchLucidEnvMutation")]
[Trait("Category", "Integration")]
[Trait("Suite", "GoldenCohort")]
public sealed class AuthorityNativeGoldenFixtureTests
{
    private const string SystemName = "AuthorityNativeGoldenWeb";
    private const string ApiName = "golden-web-api";
    private const string DeclarationName = "authority-native-golden.json";
    private const string DeclarationFormat = "json";
    private const string WorkerName = "golden-worker";
    private const string DatastoreName = "golden-metadata-sql";
    private static readonly ScopeContext Scope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject,
    };

    [Fact]
    public async Task Create_seals_decision_grade_evidence_and_repeatable_structural_manifest()
    {
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(3));
        (Guid firstRun, string firstSha) = await VerifyFreshCreateAsync(budget.Token);
        (Guid secondRun, string secondSha) = await VerifyFreshCreateAsync(budget.Token);

        Assert.NotEqual(firstRun, secondRun);
        Assert.Equal(firstSha, secondSha);
    }

    private static async Task<(Guid RunId, string ContentSha)> VerifyFreshCreateAsync(CancellationToken ct)
    {
        await using AlertLifecycleWebAppFactory factory = new();
        using HttpClient client = await factory.CreateBoundedClientAsync();
        IntegrationTestBase.WireDefaultSqlIntegrationScopeHeaders(client);
        await IntegrationTestWorkspaceModeSupport.PinGuidedWorkspaceModeForDevUserAsync(factory, ct);

        using HttpResponseMessage response = await client.PostArchitectureRequestForTestAsync(BuildRequest(), ct);
        CreateRunResponseDto created = await response.ReadJsonForTestAsync<CreateRunResponseDto>(
            IntegrationTestBase.CreateApiJsonOptions(), ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        Guid runId = Guid.Parse(created.Run.RunId);
        using IServiceScope services = factory.Services.CreateScope();
        IServiceProvider provider = services.ServiceProvider;
        RunRecord header = Assert.IsType<RunRecord>(
            await provider.GetRequiredService<IRunRepository>().GetByIdAsync(Scope, runId, ct));

        // Read only what create persisted. Neither legacy execute nor explicit finalize runs here.
        Assert.Equal(nameof(ArchitectureRunStatus.Committed), header.LegacyRunStatus);
        Guid graphId = Assert.IsType<Guid>(header.GraphSnapshotId);
        Guid findingsId = Assert.IsType<Guid>(header.FindingsSnapshotId);
        Guid manifestId = Assert.IsType<Guid>(header.GoldenManifestId);
        GraphSnapshot graph = Assert.IsType<GraphSnapshot>(
            await provider.GetRequiredService<IGraphSnapshotRepository>().GetByIdAsync(Scope, graphId, ct));
        FindingsSnapshot findings = Assert.IsType<FindingsSnapshot>(
            await provider.GetRequiredService<IFindingsSnapshotRepository>().GetByIdAsync(Scope, findingsId, ct));
        var document = await provider.GetRequiredService<IGoldenManifestRepository>().GetByIdAsync(Scope, manifestId, ct);
        Assert.NotNull(document);
        Assert.Equal(runId, document.RunId);
        Assert.Equal(graphId, document.GraphSnapshotId);
        Assert.Equal(findingsId, document.FindingsSnapshotId);
        Assert.False(string.IsNullOrWhiteSpace(document.ManifestHash));

        GoldenManifest manifest = await provider.GetRequiredService<IAuthorityCommitProjectionBuilder>()
            .BuildAsync(document, new AuthorityCommitProjectionInput { SystemName = SystemName }, ct);
        Assert.Equal(new[] { ApiName, WorkerName }, manifest.Services.Select(x => x.ServiceName).Order(StringComparer.Ordinal));
        var datastore = Assert.Single(manifest.Datastores);
        Assert.Equal(DatastoreName, datastore.DatastoreName);
        Assert.Equal(DatastoreType.Sql, datastore.DatastoreType);
        Assert.Equal(RuntimePlatform.SqlServer, datastore.RuntimePlatform);
        var api = Assert.Single(manifest.Services, x => x.ServiceName == ApiName);
        Assert.Equal(ServiceType.Api, api.ServiceType);
        Assert.Equal(RuntimePlatform.AppService, api.RuntimePlatform);
        var worker = Assert.Single(manifest.Services, x => x.ServiceName == WorkerName);
        Assert.Equal(ServiceType.Worker, worker.ServiceType);
        Assert.Equal(RuntimePlatform.ContainerApps, worker.RuntimePlatform);

        // Relationships are sealed by the graph snapshot anchor, not the current contract projection.
        Assert.Contains(graph.Edges, edge => edge.FromNodeId == api.ServiceId && edge.ToNodeId == datastore.DatastoreId
            && edge.EdgeType == GraphEdgeTypes.DependsOn);

        Assert.Equal(runId, findings.RunId);
        Assert.Equal(graphId, findings.GraphSnapshotId);
        Assert.Equal(FindingsSnapshotGenerationStatus.Complete, findings.GenerationStatus);
        Assert.Empty(findings.EngineFailures);
        Finding? transport = findings.Findings.FirstOrDefault(f => f.EngineType == "declaration-security-baseline"
            && f.Trace.RulesApplied.Contains("transport-security", StringComparer.Ordinal)
            && f.RelatedNodeIds.Contains(api.ServiceId, StringComparer.Ordinal));
        Assert.True(transport is not null, $"Expected retained declaration-backed transport finding. " +
            $"Retained: {string.Join(", ", findings.Findings.Select(f => f.Title))}. " +
            $"Checklist: {string.Join(", ", findings.ChecklistCoverage.Select(f => f.Title))}.");
        Assert.Equal(FindingClassification.DecisionGradeFinding, transport.Classification);
        Assert.Contains(api.ServiceId, transport.Trace.GraphNodeIdsExamined, StringComparer.Ordinal);
        var evidenceNode = Assert.Single(graph.Nodes, node => node.NodeId == api.ServiceId);
        Assert.Equal("InfrastructureDeclaration", evidenceNode.SourceType);
        Assert.Equal(ContextIngestionStableReferenceIds.ForInfrastructureDeclaration(DeclarationName, DeclarationFormat),
            evidenceNode.SourceId);
        Assert.Equal("false", evidenceNode.Properties["httpsonly"]);

        GetRunResponseDto review = await client.GetRunReviewForTestAsync(
            created.Run.RunId, IntegrationTestBase.CreateApiJsonOptions(), ct);
        Assert.Empty(review.Results);
        Assert.NotEmpty(document.CommittedArtifactInventory);

        ArchitectureKnowledgeModel model = Assert.IsType<ArchitectureKnowledgeModel>(
            await provider.GetRequiredService<IArchitectureKnowledgeModelAccess>().GetForLoadedRunAsync(Scope, header, ct));
        byte[] modelSha = Assert.IsType<byte[]>(KnowledgeModelContentFingerprint.TryComputeContentHashSha256(model));
        Assert.Equal(32, modelSha.Length);
        Assert.Equal(modelSha, header.PinnedKnowledgeModelContentHashSha256);
        Assert.Equal(modelSha, header.PinnedArchitectureVersionContentHashSha256);

        // The intake model carries this run's element/provenance identifiers. Verify the actual pins
        // above, and compare the run-invariant structural seal here. This is not a Hasher B re-lock.
        var inventory = CommittedArtifactInventoryFingerprintProjector.FromEntries(document.CommittedArtifactInventory);
        string sha = GoldenManifestFingerprint.ComputeContentSha256Hex(
            manifest, createTimePins: null, committedArtifactInventory: inventory);
        return (runId, sha);
    }

    private static ArchitectureRequest BuildRequest()
    {
        Dictionary<string, string> sqlProperties = new()
        {
            ["category"] = "data",
            ["datastoreType"] = "Sql",
            ["runtimePlatform"] = "SqlServer",
        };
        string sqlIdentity = InfrastructureDeclarationResourceIdentity.ForJsonResource("database", DatastoreName, sqlProperties);
        string sqlNodeId = "obj-" + InfrastructureDeclarationStableObjectIds.ForDeclaredResource(
            ContextIngestionStableReferenceIds.ForInfrastructureDeclaration(DeclarationName, DeclarationFormat),
            GraphNodeTypes.TopologyResource,
            sqlIdentity);

        string declaration = JsonSerializer.Serialize(new
        {
            resources = new[]
            {
                new { type = "appservice", name = ApiName, properties = new Dictionary<string, string>
                {
                    ["category"] = "compute",
                    ["serviceType"] = "Api",
                    ["runtimePlatform"] = "AppService",
                    ["dependsOnNodeIds"] = sqlNodeId,
                    // Deliberate synthetic configuration defect for the real declaration security engine.
                    ["httpsOnly"] = "false",
                } },
                new { type = "container", name = WorkerName, properties = new Dictionary<string, string>
                {
                    ["category"] = "compute",
                    ["serviceType"] = "Worker",
                    ["runtimePlatform"] = "ContainerApps",
                } },
                new { type = "database", name = DatastoreName, properties = sqlProperties },
            },
        });

        return new ArchitectureRequest
        {
            RequestId = "authority-native-golden-web",
            SystemName = SystemName,
            Description = "Review a synthetic Azure web API, background worker, and SQL metadata store.",
            Environment = "prod",
            CloudProvider = CloudProvider.Azure,
            IntakeTransparencyTrail = new TransparencyTrail(),
            InfrastructureDeclarations = [new InfrastructureDeclarationRequest { Name = DeclarationName, Format = DeclarationFormat, Content = declaration }],
        };
    }
}
