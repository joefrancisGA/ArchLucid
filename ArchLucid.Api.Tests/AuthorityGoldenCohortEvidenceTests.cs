using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Api.Contracts;
using ArchLucid.Api.Models;
using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.ArchitectureIntelligence.Stages;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.GoldenCorpus;
using ArchLucid.Core.Governance.PolicyPacks;
using ArchLucid.Core.Governance.PolicyPacks.CuratedRules;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Llm;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Decisioning.Compliance.Evaluators;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.Caching;
using ArchLucid.Persistence.Coordination.Replay;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Serialization;
using ArchLucid.TestSupport;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests;

/// <summary>Authority evidence contract. Does not read or write the legacy simulator baseline.</summary>
[Trait("Category", "Integration")]
[Trait("Suite", "GoldenCohort")]
[Collection("ArchLucidEnvMutation")]
public sealed class AuthorityGoldenCohortEvidenceTests(ITestOutputHelper output)
{
    internal const string Engine = "azure-inventory-security-baseline";
    internal const string FindingType = "AzureInventorySecurityBaseline";
    private const string Account =
        "/subscriptions/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/cohortstorage";
    private const string AppService =
        "/subscriptions/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/resourceGroups/rg/providers/Microsoft.Web/sites/cohortapp";
    private const string SqlDatabase =
        "/subscriptions/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/resourceGroups/rg/providers/Microsoft.Sql/servers/cohortsql/databases/cohortdb";
    private static readonly JsonSerializerOptions Json = IntegrationTestBase.CreateApiJsonOptions();
    private static readonly ScopeContext Scope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject,
    };

    [SkippableFact]
    public Task Golden_brief_commits_requested_target_platforms_without_observed_inventory() =>
        AssertGoldenTargetPlatformsAsync();

    [SkippableFact]
    public Task Golden_review_seals_explicit_target_design_without_observed_inventory() =>
        AssertGoldenTargetPlatformsAsync(CreateDesignDocument(GoldenDesignFraming + """

            Target state:
            Service: Azure App Service
            Component: Azure SQL
            """));

    [SkippableFact]
    public async Task Golden_framed_brief_drafts_topology_before_authority_seal()
    {
        RequireSql();
        await using var factory = new GoldenDesignDraftFactory();
        await AssertGoldenTargetPlatformsAsync(CreateDesignDocument(GoldenDesignFraming), factory,
            ArchLucid.Contracts.Common.RuntimePlatform.ContainerApps);
        Assert.Equal(1, factory.Completion.Calls);
    }

    private const string GoldenDesignFraming = """
        Business outcome: Deliver a web application for order entry.
        System boundary: The web application and its order datastore only.
        Fixed decision: Use managed services in one Azure region.
        Availability: Keep order entry usable during routine maintenance.
        Unacceptable failure: Losing confirmed orders.
        Architecture kind: Greenfield.

        """;

    private static ContextDocumentRequest CreateDesignDocument(string content) => new()
    {
        Name = "target-design.txt",
        ContentType = "text/plain",
        Content = content,
    };

    private sealed class GoldenDesignDraftFactory : ArchLucidApiFactory
    {
        public GoldenDesignDraftFactory() : base(sqlAuthorityStorage: true) { }

        public GoldenDesignDraftCompletion Completion { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.Configure<ArchitectureIntelligencePipelineOptions>(options =>
                {
                    options.UseLlmReview = true;
                    options.DraftGoldenTargetTopology = true;
                });
                services.AddScoped(sp => new GoldenTargetTopologyDraftStage(
                    sp.GetRequiredService<IOptionsMonitor<ArchitectureIntelligencePipelineOptions>>(),
                    sp.GetRequiredService<IArchitectureRequestRepository>(),
                    Completion));
            });
        }
    }

    private sealed class GoldenDesignDraftCompletion : IAgentCompletionClient
    {
        public int Calls { get; private set; }

        public Task<string> CompleteJsonAsync(string systemPrompt, string userPrompt, int? maxTokens = null,
            float? temperature = null, CancellationToken cancellationToken = default)
        {
            Calls++;
            Assert.Contains("App Service or Container Apps", userPrompt, StringComparison.Ordinal);
            Assert.DoesNotContain("Target state:", userPrompt, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(180, maxTokens);
            return Task.FromResult("""{"appPlatform":"Azure Container Apps","datastorePlatform":"Azure SQL"}""");
        }
    }

    private async Task AssertGoldenTargetPlatformsAsync(ContextDocumentRequest? targetDesign = null,
        ArchLucidApiFactory? suppliedFactory = null, ArchLucid.Contracts.Common.RuntimePlatform? expectedAppPlatform = null)
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        FocusedBoundaryTestEvidence.Stage(output, "design-bootstrap");
        await using ArchLucidApiFactory? ownedFactory = suppliedFactory is null ? new(sqlAuthorityStorage: true) : null;
        ArchLucidApiFactory factory = suppliedFactory ?? ownedFactory!;
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        FocusedBoundaryTestEvidence.Stage(output, "design-guided-workspace");
        using HttpResponseMessage preferences = await client.PutAsJsonAsync("/v1/user/preferences/workspace-mode",
            new ArchLucid.Contracts.User.SetWorkspaceModeRequest { Mode = ArchLucid.Contracts.User.WorkspaceModeValues.Guided }, Json, ct);
        await preferences.EnsureSuccessForTestAsync();

        var item = new GoldenCohortItem { Id = "gc-001", Title = "Baseline Azure web workload (single region)" };
        ArchitectureRequest request = GoldenCohortArchitectureRequestFactory.FromCohortItem(item);
        if (targetDesign is not null)
            request.Documents.Add(targetDesign);
        FocusedBoundaryTestEvidence.Stage(output, "design-request-seals");
        var (header, _) = await CreateAndReadSnapshotAsync(factory, client, "golden-target-design", ct, request);
        FocusedBoundaryTestEvidence.Stage(output, "design-no-observed-inventory");
        Assert.DoesNotContain(ReadPins(header), row => row.Provider == "azure-extractor");
        FocusedBoundaryTestEvidence.Stage(output, "design-commit-readback");
        CommitRunResponse commit = await AssertVerifiedSealAsync(client, header, ct);

        // The contract's Services and Datastores describe the target architecture, not an observed inventory.
        bool app = commit.Manifest.Services.Any(service => service.RuntimePlatform is
            ArchLucid.Contracts.Common.RuntimePlatform.AppService or ArchLucid.Contracts.Common.RuntimePlatform.ContainerApps);
        bool sql = commit.Manifest.Datastores.Any(datastore =>
            datastore.RuntimePlatform == ArchLucid.Contracts.Common.RuntimePlatform.SqlServer);
        FocusedBoundaryTestEvidence.Stage(output, (app, sql) switch
        {
            (true, true) => "design-both-platforms",
            (true, false) => "design-app-platform-only",
            (false, true) => "design-sql-only",
            _ => "design-neither-platform",
        });
        if (!app || !sql)
        {
            FocusedBoundaryTestEvidence.Stage(output, "design-read-pinned-input-model");
            using IServiceScope services = factory.Services.CreateScope();
            var agentResults = services.ServiceProvider.GetRequiredService<
                ArchLucid.Persistence.Data.Repositories.IAgentResultRepository>();
            var proposalRows = (await agentResults.GetByRunIdAsync(Scope, header.RunId.ToString("D"), ct))
                .Where(row => row.AgentType == ArchLucid.Contracts.Common.AgentType.Topology).ToArray();
            bool proposalHasApp = proposalRows.Any(row => row.ProposedChanges?.AddedServices.Any(service =>
                service.RuntimePlatform is ArchLucid.Contracts.Common.RuntimePlatform.AppService
                    or ArchLucid.Contracts.Common.RuntimePlatform.ContainerApps) == true);
            bool proposalHasSql = proposalRows.Any(row => row.ProposedChanges?.AddedDatastores.Any(datastore =>
                datastore.RuntimePlatform == ArchLucid.Contracts.Common.RuntimePlatform.SqlServer) == true);
            FocusedBoundaryTestEvidence.Stage(output, proposalRows.Length == 0 ? "design-no-persisted-topology-result" :
                (proposalHasApp, proposalHasSql) switch
                {
                    (true, true) => "design-persisted-proposal-both",
                    (true, false) => "design-persisted-proposal-app-only",
                    (false, true) => "design-persisted-proposal-sql-only",
                    _ => "design-persisted-result-no-requested-platforms",
                });
            var models = services.ServiceProvider.GetRequiredService<
                ArchLucid.Application.ArchitectureIntelligence.IArchitectureKnowledgeModelAccess>();
            var model = string.IsNullOrWhiteSpace(header.KnowledgeModelId)
                ? null
                : await models.GetForLoadedRunAsync(Scope, header, ct);
            bool carriesRequirements = model is not null && request.RequiredCapabilities.All(capability =>
                model.Elements.Any(element => element.Kind ==
                    ArchLucid.Contracts.ArchitectureIntelligence.ArchitectureElementKind.FunctionalRequirement &&
                    string.Equals(element.Name, capability, StringComparison.OrdinalIgnoreCase)));
            bool hasTopology = model?.Elements.Any(element =>
                (element.Kind is ArchLucid.Contracts.ArchitectureIntelligence.ArchitectureElementKind.Component or
                    ArchLucid.Contracts.ArchitectureIntelligence.ArchitectureElementKind.DeploymentTopology) &&
                element.LifecycleScope !=
                    ArchLucid.Contracts.ArchitectureIntelligence.ArchitectureLifecycleScope.CurrentState) == true;
            FocusedBoundaryTestEvidence.Stage(output, model is null ? "design-no-readable-pinned-model" :
                !carriesRequirements ? "design-required-capabilities-not-in-pinned-model" :
                !hasTopology ? "design-requirements-retained-no-target-topology" :
                "design-topology-present-required-platforms-missing");
        }
        Assert.True(app && sql, "The committed target design should propose an app platform and Azure SQL for the Golden brief.");
        if (expectedAppPlatform is { } expected)
            Assert.Contains(commit.Manifest.Services, service => service.RuntimePlatform == expected);
    }

    [SkippableFact]
    public async Task Fresh_golden_anchor_retains_both_decision_traces_for_comparison()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        var golden = new GoldenCohortItem { Id = "gc-001", Title = "Baseline Azure web workload (single region)" };
        var (first, firstSnapshot) = await CreateAndReadAsync("a");
        var (second, secondSnapshot) = await CreateAndReadAsync("b");
        Assert.Equal(first.PinnedPolicyPackIdsHashSha256, second.PinnedPolicyPackIdsHashSha256);
        Assert.Equal(first.PinnedEvidencePackagePinsHashSha256, second.PinnedEvidencePackagePinsHashSha256);
        Assert.NotEqual(first.DecisionTraceId, second.DecisionTraceId);
        byte[] firstExport = await ReadTraceExportAsync(client, first.RunId, ct);
        byte[] secondExport = await ReadTraceExportAsync(client, second.RunId, ct);
        output.WriteLine($"gc-001 fresh trace SHA256: {Convert.ToHexString(SHA256.HashData(firstExport))} / {Convert.ToHexString(SHA256.HashData(secondExport))}");

        // Only the focused synthetic fixture writes these optional artifacts. It never reads or re-locks the cohort.
        string? evidenceDirectory = Environment.GetEnvironmentVariable("ARCHLUCID_FRESH_GOLDEN_TRACE_DIRECTORY");
        if (!string.IsNullOrWhiteSpace(evidenceDirectory))
        {
            Directory.CreateDirectory(evidenceDirectory);
            await File.WriteAllBytesAsync(Path.Combine(evidenceDirectory, "gc-001-fresh-a.json"), firstExport, ct);
            await File.WriteAllBytesAsync(Path.Combine(evidenceDirectory, "gc-001-fresh-b.json"), secondExport, ct);
        }

        using IServiceScope services = factory.Services.CreateScope();
        IDecisionTraceRepository traceRepository = services.ServiceProvider.GetRequiredService<IDecisionTraceRepository>();
        var firstTrace = await ReadTraceAsync(first);
        var secondTrace = await ReadTraceAsync(second);
        JsonElement firstDecisions = ProjectDecisions(firstTrace, firstSnapshot);
        JsonElement secondDecisions = ProjectDecisions(secondTrace, secondSnapshot);
        bool matches = firstDecisions.GetRawText() == secondDecisions.GetRawText();
        if (!string.IsNullOrWhiteSpace(evidenceDirectory))
        {
            await File.WriteAllBytesAsync(Path.Combine(evidenceDirectory, "gc-001-fresh-comparison.json"),
                JsonSerializer.SerializeToUtf8Bytes(new
                {
                    caseId = "gc-001",
                    purpose = "current-build-only",
                    historicalDecisionEquivalence = "not_established",
                    matches,
                    firstSha256 = Convert.ToHexString(SHA256.HashData(firstExport)),
                    secondSha256 = Convert.ToHexString(SHA256.HashData(secondExport)),
                    firstDecisions,
                    secondDecisions,
                    firstScope = new { firstTrace.RunId, firstTrace.FindingsSnapshotId, findingReferences = ExportFindingReferences(firstSnapshot) },
                    secondScope = new { secondTrace.RunId, secondTrace.FindingsSnapshotId, findingReferences = ExportFindingReferences(secondSnapshot) },
                }, Json), ct);
        }
        Assert.False(string.IsNullOrWhiteSpace(firstTrace.RuleSetHash));
        Assert.Equal(firstDecisions.GetRawText(), secondDecisions.GetRawText());

        async Task<(RunRecord Run, FindingsSnapshot Snapshot)> CreateAndReadAsync(string suffix)
        {
            ArchitectureRequest request = GoldenCohortArchitectureRequestFactory.FromCohortItem(golden);
            // Unique admission keys, identical workload description, capabilities, scope and pins.
            request.RequestId += $"-trace-{suffix}";
            request.SystemName += $"-trace-{suffix}";
            return await CreateAndReadSnapshotAsync(factory, client, suffix, ct, request);
        }

        async Task<RuleAuditTracePayload> ReadTraceAsync(RunRecord run)
        {
            var trace = Assert.IsType<RuleAuditTraceDto>(
                await traceRepository.GetByIdAsync(Scope, Assert.IsType<Guid>(run.DecisionTraceId), ct));
            Assert.Equal(run.RunId, trace.RuleAudit.RunId);
            Assert.Equal(run.FindingsSnapshotId, trace.RuleAudit.FindingsSnapshotId);
            return trace.RuleAudit;
        }
    }

    private static JsonElement ProjectDecisions(RuleAuditTracePayload trace, FindingsSnapshot snapshot)
    {
        // Compare the published finding dimensions, not the generated run-specific IDs.
        var byId = ProjectFindingReferences(snapshot);
        return JsonSerializer.SerializeToElement(new
        {
            trace.RuleSetId,
            trace.RuleSetVersion,
            trace.RuleSetHash,
            applied = trace.AppliedRuleIds.Order(StringComparer.Ordinal),
            accepted = Project(trace.AcceptedFindingIds),
            required = Project(trace.RequiredFindingIds),
            allowed = Project(trace.AllowedFindingIds),
            preferred = Project(trace.PreferredFindingIds),
            rejected = Project(trace.RejectedFindingIds),
            warnings = trace.Warnings.Select(warning => JsonSerializer.SerializeToElement(new
            {
                warning.RuleId, warning.Severity, fields = warning.MissingFieldPaths.Order(StringComparer.Ordinal),
            }, Json)).OrderBy(warning => warning.GetRawText(), StringComparer.Ordinal),
        }, Json);

        IEnumerable<JsonElement> Project(IEnumerable<string> ids) => ids.Select(id => byId[id])
            .OrderBy(decision => decision.GetRawText(), StringComparer.Ordinal);
    }

    private static JsonElement ExportFindingReferences(FindingsSnapshot snapshot) =>
        JsonSerializer.SerializeToElement(ProjectFindingReferences(snapshot).OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new { findingId = pair.Key, dimensions = pair.Value }), Json);

    private static Dictionary<string, JsonElement> ProjectFindingReferences(FindingsSnapshot snapshot) =>
        snapshot.Findings.ToDictionary(finding => finding.FindingId, finding => JsonSerializer.SerializeToElement(new
        {
            finding.FindingType, finding.EngineType, finding.Category, finding.Severity,
            finding.EnforcementTier, finding.Classification, finding.PolicyRuleId,
        }, Json), StringComparer.Ordinal);

    [SkippableFact]
    public async Task Changed_policy_rejects_old_pin_at_committed_replay_and_new_admission_seals()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        await UploadInventoryAsync(client, ct);
        var (prior, _) = await CreateAndReadSnapshotAsync(factory, client, "old-policy", ct);
        await AssertVerifiedSealAsync(client, prior, ct);
        byte[] sealedPriorTrace = await ReadTraceExportAsync(client, prior.RunId, ct);

        await RequireInventoryInPolicyAsync(client, ct);
        using HttpResponseMessage stale = await client.PostReviewReplayForTestAsync(null, prior.RunId.ToString("D"),
            commitReplay: true, manifestVersionOverride: ReplaySession.NewReplayCommittedManifestVersion(), cancellationToken: ct);
        string problem = await stale.Content.ReadAsStringAsync(ct);
        Assert.False(stale.IsSuccessStatusCode, problem);
        Assert.Contains("policy pack pin drift", problem, StringComparison.OrdinalIgnoreCase);

        var (fresh, _) = await CreateAndReadSnapshotAsync(factory, client, "new-policy", ct);
        Assert.Equal(prior.PinnedEvidencePackagePinsHashSha256, fresh.PinnedEvidencePackagePinsHashSha256);
        Assert.False(prior.PinnedPolicyPackIdsHashSha256!.SequenceEqual(fresh.PinnedPolicyPackIdsHashSha256!));
        await AssertVerifiedSealAsync(client, fresh, ct);
        Assert.Equal(sealedPriorTrace, await ReadTraceExportAsync(client, prior.RunId, ct));

        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        var retained = Assert.IsType<RunRecord>(await runs.GetByIdAsync(Scope, prior.RunId, ct));
        Assert.Equal(prior.GoldenManifestId, retained.GoldenManifestId);
        Assert.Equal(prior.PinnedPolicyPackIdsHashSha256, retained.PinnedPolicyPackIdsHashSha256);
        using HttpResponseMessage original = await client.PostAsJsonAsync("/v1/authority/replay",
            new { runId = prior.RunId, mode = ReplayMode.ReconstructOnly }, Json, ct);
        ReplayResponse reconstruction = await original.ReadJsonForTestAsync<ReplayResponse>(Json, ct);
        Assert.True(reconstruction.Validation.ManifestHashMatches);
        Assert.False(reconstruction.HasRebuildOutput);
    }

    [SkippableFact]
    public async Task Imported_curated_policy_preserves_provider_mapping_and_rationale_in_review()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        const string ruleId = "fixture-review-provider-scope";
        const string rationale = "Only the two recorded providers apply to this imported control.";
        string authored = JsonSerializer.Serialize(new
        {
            schemaVersion = 3, kind = "curated-policy-pack-rules", rules = new[]
            {
                new { id = ruleId, title = "Scoped review control", description = rationale, severity = "High",
                    applicabilityConditions = new { cloudProvider = new[] { "Azure", "Aws" } } },
            },
        });
        using HttpResponseMessage created = await client.PostAsJsonAsync("/v1/policy-packs", new
        {
            name = "Provider scope review fixture", description = "Synthetic curated import", packType = "ProjectCustom",
            initialContentJson = JsonSerializer.Serialize(new
            {
                complianceRuleKeys = new[] { ruleId },
                metadata = new Dictionary<string, string> { [PolicyPackCuratedRulesMetadataKey.V1] = authored },
            }),
        }, Json, ct);
        PolicyPack pack = await created.ReadJsonForTestAsync<PolicyPack>(Json, ct);
        using HttpResponseMessage assignment = await client.PostAsJsonAsync($"/v1/policy-packs/{pack.PolicyPackId:D}/assign",
            new { version = "1.0.0", isPinned = true }, Json, ct);
        await assignment.EnsureSuccessForTestAsync();

        using IDisposable ambient = AmbientScopeContext.Push(Scope);
        using IServiceScope services = factory.Services.CreateScope();
        var provider = services.ServiceProvider
            .GetRequiredService<ArchLucid.Decisioning.Compliance.Loaders.IComplianceRulePackProvider>();
        GraphSnapshot reviewGraph = new()
        {
            Nodes = [new() { NodeId = "curated-fixture-resource", Label = "Fixture resource",
                NodeType = GraphNodeTypes.TopologyResource, Category = "TenantCurated" }],
        };
        GraphComplianceEvaluator evaluator = new();
        foreach (var cloud in new[] { ArchLucid.Contracts.Common.CloudProvider.Azure, ArchLucid.Contracts.Common.CloudProvider.Aws })
        {
            using IDisposable target = PilotModeGovernanceScope.BeginCloudTarget(cloud);
            var applied = await provider.GetRulePackAsync(ct);
            var rule = Assert.Single(applied.Rules, row => row.RuleId == ruleId);
            Assert.Equal(new[] { "Azure", "Aws" }, rule.Applicability!.CloudProviders);
            var evaluated = Assert.Single(evaluator.Evaluate(reviewGraph, applied).Violations, row => row.RuleId == ruleId);
            Assert.Contains(rationale, evaluated.Description);
            Assert.Contains("curated-fixture-resource", evaluated.AffectedNodeIds);
        }
        using (PilotModeGovernanceScope.BeginCloudTarget(ArchLucid.Contracts.Common.CloudProvider.Gcp))
        {
            var applied = await provider.GetRulePackAsync(ct);
            Assert.DoesNotContain(evaluator.Evaluate(reviewGraph, applied).Violations, row => row.RuleId == ruleId);
        }

        var (review, _) = await CreateAndReadSnapshotAsync(factory, client, "curated-policy-provider", ct);
        Assert.Contains(pack.PolicyPackId.ToString("D"), review.PinnedPolicyPackIdsJson, StringComparison.OrdinalIgnoreCase);
        await AssertVerifiedSealAsync(client, review, ct);
    }

    [SkippableFact]
    public async Task Sealed_audit_download_hashes_the_new_receipt_without_replacing_historical_evidence()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        using IDisposable ambient = AmbientScopeContext.Push(Scope);
        using IServiceScope services = factory.Services.CreateScope();
        IServiceProvider provider = services.ServiceProvider;
        var frameworkRepository = provider.GetRequiredService<IAuditFrameworkRepository>();
        var collection = provider.GetRequiredService<IAuditEvidenceSnapshotCollectionService>();
        var inventory = provider.GetRequiredService<IAzureInventorySnapshotRepository>();
        Guid frameworkId = Guid.NewGuid(), controlId = Guid.NewGuid();
        byte[] spec = """{"name":"Disposable public-network audit fixture"}"""u8.ToArray();
        var imported = await frameworkRepository.ImportAsync(Scope.TenantId,
            new AuditFrameworkRecord
            {
                FrameworkId = frameworkId, TenantId = Scope.TenantId, Name = "Disposable inventory audit",
                Version = "1.0", SourceReference = "synthetic-fixture", Status = AuditFrameworkStatus.Active,
                SpecBlob = spec, ContentHashSha256 = SHA256.HashData(spec), CreatedUtc = DateTime.UtcNow,
            },
            [new() { FrameworkId = frameworkId, TenantId = Scope.TenantId, ControlId = controlId,
                ControlNumber = "INV-1", Title = "Inventory" }],
            new Dictionary<Guid, IReadOnlyDictionary<string, string>>(),
            [new() { FrameworkId = frameworkId, TenantId = Scope.TenantId, ControlId = controlId,
                RequirementId = Guid.NewGuid(), Name = "Scoped inventory", EvidenceType = AuditEvidenceTypeNames.Inventory }],
            ct);
        Assert.True(imported.Succeeded, imported.ErrorMessage);
        var created = await collection.TryCreateAssessmentAsync(Scope, frameworkId, "fixture-auditor",
            ["aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"], null, null, ct);
        Assert.True(created.Succeeded, created.ErrorMessage);
        Guid assessment = Assert.IsType<Guid>(created.AssessmentId);
        var older = await CollectAsync(await UploadInventoryAsync(client, ct));
        var oldDownload = await DownloadAsync(older);
        Assert.DoesNotContain("Independent deterministic verification", oldDownload.Text);

        var newer = await CollectAsync(await UploadInventoryAsync(client, ct, newerCapture: true, publicNetworkDisabled: true));
        var newDownload = await DownloadAsync(newer);
        Assert.Contains("publicNetworkAccess=Disabled", newDownload.Text);
        Assert.Contains("does not establish network reachability or live state", newDownload.Text);
        Assert.NotEqual(older.AuditEvidenceSnapshotId, newer.AuditEvidenceSnapshotId);
        Assert.Equal(oldDownload, await DownloadAsync(older));

        async Task<AuditEvidenceSnapshotCollectionResult> CollectAsync(Guid package)
        {
            while (true)
            {
                var current = await inventory.TryGetByPackageIdAsync(Scope, package, ct);
                if (current is { CaptureStatus: AzureInventoryCaptureStatus.Succeeded })
                {
                    var seal = await collection.TryCollectSnapshotAsync(Scope, assessment, [current.SnapshotId], ct);
                    Assert.True(seal.Succeeded, seal.ErrorMessage);
                    return seal;
                }
                Assert.False(current?.CaptureStatus == AzureInventoryCaptureStatus.Failed, "The synthetic inventory capture failed.");
                await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
            }
        }

        async Task<(string RootHash, string EvidenceHash, string Text)> DownloadAsync(AuditEvidenceSnapshotCollectionResult seal)
        {
            using HttpResponseMessage response = await client.GetAsync(
                $"/v1/infra-evidence/audit-assessments/{assessment:D}/snapshots/{seal.AuditEvidenceSnapshotId:D}/evidence-package.zip", ct);
            await response.EnsureSuccessForTestAsync();
            Assert.Equal("application/zip", response.Content.Headers.ContentType?.MediaType);
            using var zip = new ZipArchive(new MemoryStream(await response.Content.ReadAsByteArrayAsync(ct)));
            var evidence = Assert.Single(zip.Entries, row => row.FullName.EndsWith("/Automated-Evidence.md", StringComparison.Ordinal));
            var hashes = Assert.Single(zip.Entries, row => row.FullName.EndsWith("/Evidence-Hashes.json", StringComparison.Ordinal));
            await using Stream hashesStream = hashes.Open();
            using JsonDocument hashDoc = await JsonDocument.ParseAsync(hashesStream, cancellationToken: ct);
            string rootHash = hashDoc.RootElement.GetProperty("snapshotRootHashSha256").GetString()!;
            Assert.Equal(Convert.ToHexString(seal.EvidenceHashSha256!), rootHash);
            var file = Assert.Single(hashDoc.RootElement.GetProperty("files").EnumerateArray(),
                row => row.GetProperty("path").GetString() == evidence.FullName);
            await using Stream payload = evidence.Open();
            using var bytes = new MemoryStream();
            await payload.CopyToAsync(bytes, ct);
            string evidenceHash = Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
            Assert.Equal(file.GetProperty("sha256").GetString(), evidenceHash);
            return (rootHash, evidenceHash, System.Text.Encoding.UTF8.GetString(bytes.ToArray()));
        }
    }

    [SkippableFact]
    public async Task Pinned_typed_inventory_produces_a_scoped_cited_finding_and_verified_seal()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        Guid packageId = await UploadInventoryAsync(client, ct);

        (RunRecord header, FindingsSnapshot snapshot) = await CreateAndReadSnapshotAsync(factory, client, "typed", ct);
        PinnedEvidencePackageRow pin = Assert.Single(ReadPins(header), row => row.Provider == "azure-extractor");
        Assert.Equal(packageId, pin.PackageId);
        Assert.NotNull(pin.CollectionUtc);

        Finding finding = Assert.Single(snapshot.Findings, row => row.EngineType == Engine && row.FindingType == FindingType);
        Assert.Equal("Security", finding.Category);
        Assert.IsType<RequirementFindingPayload>(finding.Payload);
        FindingsSnapshot persisted = await ReadPersistedSnapshotJsonAsync(factory, header, snapshot.FindingsSnapshotId, ct);
        Finding cited = Assert.Single(persisted.Findings, row => row.FindingId == finding.FindingId);
        Assert.Contains(Account, cited.EvidenceRefs, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(snapshot.EngineFailures, failure => failure.EngineType == Engine);
        Assert.DoesNotContain(snapshot.InsightDensityCuration?.HeldCheckLedgerEntries ?? [],
            held => held.EngineTypes.Contains(Engine));

        await AssertVerifiedSealAsync(client, header, ct);
    }

    [SkippableFact]
    public async Task Pinned_app_and_database_are_reported_without_claiming_coverage_or_missing_sql()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);

        Guid fullPackage = await UploadInventoryAsync(client, ct, includeAppService: true, includeSqlDatabase: true);
        var (fullRun, fullSnapshot) = await CreateAndReadSnapshotAsync(factory, client, "app-and-sql", ct);
        ResourceAnalysisCoverageDetail full = AssertPinnedIncompleteCoverage(fullRun, fullSnapshot, fullPackage);
        AssertUnsupported(full, AppService, "Microsoft.Web/sites");
        AssertUnsupported(full, SqlDatabase, "Microsoft.Sql/servers/databases");
        await AssertVerifiedSealAsync(client, fullRun, ct);

        Guid partialPackage = await UploadInventoryAsync(client, ct, newerCapture: true, includeAppService: true);
        Assert.NotEqual(fullPackage, partialPackage);
        var (partialRun, partialSnapshot) = await CreateAndReadSnapshotAsync(factory, client, "app-without-sql-evidence", ct);
        Assert.NotEqual(fullRun.RunId, partialRun.RunId);
        ResourceAnalysisCoverageDetail partial = AssertPinnedIncompleteCoverage(partialRun, partialSnapshot, partialPackage);
        AssertUnsupported(partial, AppService, "Microsoft.Web/sites");
        Assert.DoesNotContain(partial.Rows,
            row => string.Equals(row.ResourceType, "Microsoft.Sql/servers/databases", StringComparison.OrdinalIgnoreCase));

        // The capture records what was supplied, not proof that the SQL database is absent from the environment.
        FindingsSnapshot persisted = await ReadPersistedSnapshotJsonAsync(factory, partialRun, partialSnapshot.FindingsSnapshotId, ct);
        Finding storageFinding = Assert.Single(persisted.Findings, row => row.EngineType == Engine && row.FindingType == FindingType);
        Assert.Contains(Account, storageFinding.EvidenceRefs, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(persisted.Findings,
            finding => finding.EvidenceRefs.Contains(SqlDatabase, StringComparer.OrdinalIgnoreCase));
        await AssertVerifiedSealAsync(client, partialRun, ct);

        output.WriteLine("Full capture: App Service and SQL Database present, both unsupported by the baseline engine. "
            + "Reduced capture: App Service present, no synthesized SQL row or finding reference, coverage incomplete.");

        static ResourceAnalysisCoverageDetail AssertPinnedIncompleteCoverage(RunRecord run, FindingsSnapshot snapshot, Guid package)
        {
            Assert.Equal(package, Assert.Single(ReadPins(run), row => row.Provider == "azure-extractor").PackageId);
            ResourceAnalysisCoverageDetail coverage = Assert.IsType<ResourceAnalysisCoverageDetail>(snapshot.ResourceCoverage);
            Assert.Equal(package, coverage.EvidenceArtifactId);
            Assert.Equal(AnalysisCoverageStates.Incomplete, coverage.State);
            Assert.True(snapshot.ResourceAnalysisCoverageIncomplete);
            Assert.Equal(0, coverage.OmittedRows);
            return coverage;
        }

        static void AssertUnsupported(ResourceAnalysisCoverageDetail coverage, string id, string type)
        {
            ResourceAnalysisCoverageRow row = Assert.Single(coverage.Rows,
                value => string.Equals(value.ResourceId, id, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(type, row.ResourceType, ignoreCase: true);
            Assert.Equal("unsupported", row.State);
            Assert.Equal("capability_unsupported", row.Reason);
            Assert.Null(row.FindingCount);
        }
    }

    [SkippableFact]
    public async Task New_inventory_without_public_ip_does_not_rewrite_sealed_review_artifacts()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);

        Guid oldPackage = await UploadInventoryAsync(client, ct, includePublicIp: true);
        var (original, _) = await CreateAndReadSnapshotAsync(factory, client, "public-ip-initial", ct);
        Assert.Equal(oldPackage, Assert.Single(ReadPins(original), item => item.Provider == "azure-extractor").PackageId);
        CommitRunResponse initialSeal = await AssertVerifiedSealAsync(client, original, ct);
        byte[] initialTrace = await ReadTraceFromExportAsync();

        Guid newPackage = await UploadInventoryAsync(client, ct, newerCapture: true);
        Assert.NotEqual(oldPackage, newPackage);
        var (fresh, _) = await CreateAndReadSnapshotAsync(factory, client, "public-ip-removed", ct);
        Assert.Equal(newPackage, Assert.Single(ReadPins(fresh), item => item.Provider == "azure-extractor").PackageId);
        Assert.NotEqual(original.RunId, fresh.RunId);

        CommitRunResponse replayedSeal = await AssertVerifiedSealAsync(client, original, ct);
        Assert.Equal(initialSeal.CommittedArtifactInventory.Select(item => (item.ArtifactName, item.ContentHashSha256)),
            replayedSeal.CommittedArtifactInventory.Select(item => (item.ArtifactName, item.ContentHashSha256)));
        byte[] replayedTrace = await ReadTraceFromExportAsync();
        Assert.Equal(initialTrace, replayedTrace);
        Assert.Equal(SHA256.HashData(initialTrace), SHA256.HashData(replayedTrace));

        using HttpResponseMessage replay = await client.PostAsJsonAsync("/v1/authority/replay",
            new { runId = original.RunId, mode = ReplayMode.ReconstructOnly }, Json, ct);
        ReplayResponse summary = await replay.ReadJsonForTestAsync<ReplayResponse>(Json, ct);
        Assert.Equal(original.RunId, summary.RunId);
        Assert.True(summary.Validation.ManifestHashMatches);
        Assert.False(summary.HasRebuildOutput);

        async Task<byte[]> ReadTraceFromExportAsync()
        {
            using HttpResponseMessage export = await client.GetAsync(
                $"/v1/architecture/review/{original.RunId:D}/review-trail/export", ct);
            await export.EnsureSuccessForTestAsync();
            using var buffer = new MemoryStream(await export.Content.ReadAsByteArrayAsync(ct), writable: false);
            using var zip = new ZipArchive(buffer, ZipArchiveMode.Read);
            var entry = Assert.IsType<ZipArchiveEntry>(zip.GetEntry("decision-traces.json"));
            await using Stream trace = entry.Open();
            using var destination = new MemoryStream();
            await trace.CopyToAsync(destination, ct);
            Assert.True(destination.Length > 0);
            return destination.ToArray();
        }
    }

    [SkippableFact]
    public async Task Missing_optional_inventory_holds_the_named_check_without_inventing_a_finding()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);

        (RunRecord header, FindingsSnapshot snapshot) = await CreateAndReadSnapshotAsync(factory, client, "optional", ct);
        Assert.DoesNotContain(ReadPins(header), pin => pin.Provider == "azure-extractor");
        Assert.DoesNotContain(snapshot.Findings, finding => finding.EngineType == Engine || finding.FindingType == FindingType);
        Assert.DoesNotContain(snapshot.EngineFailures, failure => failure.EngineType == Engine);
        Assert.Contains(snapshot.InsightDensityCuration?.HeldCheckLedgerEntries ?? [],
            held => held.InputCode == HeldCheckInputCode.AzureInventoryZip && held.EngineTypes.Contains(Engine));

        await AssertVerifiedSealAsync(client, header, ct);
    }

    [SkippableFact]
    public async Task Same_tenant_other_project_cannot_read_replay_or_export_a_warm_snapshot()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(3));
        CancellationToken ct = budget.Token;
        FocusedBoundaryTestEvidence.Stage(output, "scope-host-start");
        await using WarmCacheSqlApiFactory factory = new();
        using HttpClient owner = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        FocusedBoundaryTestEvidence.Stage(output, "scope-seed-evidence");
        await UploadInventoryAsync(owner, ct);

        (RunRecord header, FindingsSnapshot snapshot) = await CreateAndReadSnapshotAsync(factory, owner, "warm-isolation", ct);
        Finding protectedFinding = Assert.Single(snapshot.Findings, row => row.EngineType == Engine && row.FindingType == FindingType);
        string readUrl = $"/v1/architecture/review/{header.RunId:D}/findings";
        string exportUrl = $"/v1/architecture/review/{header.RunId:D}/review-trail/export";
        string careerZipUrl = $"/v1/artifacts/reviews/{header.RunId:D}/export";
        const string replayUrl = "/v1/authority/replay";
        var replayRequest = new { runId = header.RunId, mode = ReplayMode.ReconstructOnly };

        using (HttpResponseMessage read = await owner.GetAsync(readUrl, ct))
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-owner-read", HttpStatusCode.OK, read);
            FocusedBoundaryTestEvidence.Stage(output, "scope-owner-read-payload");
            RunFindingsListResponse visible = await read.ReadJsonForTestAsync<RunFindingsListResponse>(Json, ct);
            Assert.Contains(visible.Items, item => item.FindingId == protectedFinding.FindingId);
        }
        using (HttpResponseMessage replay = await owner.PostAsJsonAsync(replayUrl, replayRequest, Json, ct))
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-owner-replay", HttpStatusCode.OK, replay);
            FocusedBoundaryTestEvidence.Stage(output, "scope-owner-replay-payload");
            ReplayResponse visible = await replay.ReadJsonForTestAsync<ReplayResponse>(Json, ct);
            Assert.Equal(header.RunId, visible.RunId);
            Assert.True(visible.Validation.FindingsPresent);
            Assert.True(visible.Validation.ManifestHashMatches);
            Assert.False(visible.HasRebuildOutput);
        }
        using (HttpResponseMessage export = await owner.GetAsync(exportUrl, ct))
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-owner-export", HttpStatusCode.OK, export);
            FocusedBoundaryTestEvidence.Stage(output, "scope-owner-export-payload");
            Assert.Equal("application/zip", export.Content.Headers.ContentType?.MediaType);

            byte[] zipBytes = await export.Content.ReadAsByteArrayAsync(ct);
            await using var zipStream = new MemoryStream(zipBytes, writable: false);
            using ZipArchive bundle = new(zipStream, ZipArchiveMode.Read);

            ZipArchiveEntry summary = Assert.IsType<ZipArchiveEntry>(bundle.GetEntry("run-summary.json"));
            await using Stream summaryBytes = summary.Open();
            using JsonDocument summaryJson = await JsonDocument.ParseAsync(summaryBytes, cancellationToken: ct);
            Assert.Equal(header.RunId, Guid.Parse(summaryJson.RootElement.GetProperty("runId").GetString()!));
            Assert.True(summaryJson.RootElement.GetProperty("isCommitted").GetBoolean());
            Assert.NotNull(bundle.GetEntry("decision-traces.json"));
        }
        // This direct-intake fixture has no asserted career trail. The review trail can be exported,
        // but the separate career ZIP must remain blocked and must not disclose bytes.
        using (HttpResponseMessage archive = await owner.GetAsync(careerZipUrl, ct))
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-owner-career-zip-held", HttpStatusCode.Conflict, archive);
            FocusedBoundaryTestEvidence.Stage(output, "scope-owner-career-zip-problem");
            Assert.Equal("application/problem+json", archive.Content.Headers.ContentType?.MediaType);
            using JsonDocument problem = JsonDocument.Parse(await archive.Content.ReadAsStringAsync(ct));
            Assert.Equal(ProblemTypes.CareerArtifactBlocked, problem.RootElement.GetProperty("type").GetString());
            Assert.Equal("asserted_trail_empty", problem.RootElement.GetProperty("blockReasonCode").GetString());
        }

        FocusedBoundaryTestEvidence.Stage(output, "scope-seed-other-project");
        Guid otherProject = Guid.NewGuid();
        await AddProjectInSameWorkspaceAsync(factory.SqlConnectionString, otherProject, ct);
        using HttpClient other = Security.IntegrationTestTenantIsolationClients.CreateScopedClient(
            factory, Scope.TenantId, Scope.WorkspaceId, otherProject);

        // A positive control proves this project can use the same HTTP surface, rather than being
        // rejected by authentication or a nonexistent project before reaching the ownership check.
        using HttpResponseMessage otherCreate = await other.PostArchitectureRequestForTestAsync(CreateRequest("other-project"), ct);
        FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-other-create", HttpStatusCode.Created, otherCreate);
        FocusedBoundaryTestEvidence.Stage(output, "scope-other-run-ownership");
        CreateRunResponseDto ownRun = await otherCreate.ReadJsonForTestAsync<CreateRunResponseDto>(Json, ct);
        ScopeContext otherScope = new() { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = otherProject };
        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        var otherHeader = Assert.IsType<RunRecord>(await runs.GetByIdAsync(otherScope, Guid.Parse(ownRun.Run.RunId), ct));
        Assert.Equal(otherProject, otherHeader.ScopeProjectId);
        using HttpResponseMessage otherOwnRead = await other.GetAsync($"/v1/architecture/review/{otherHeader.RunId:D}/findings", ct);
        FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-other-own-read", HttpStatusCode.OK, otherOwnRead);

        // The normal scoped SQL repository read in CreateAndReadSnapshotAsync primed the real cache.
        FocusedBoundaryTestEvidence.Stage(output, "scope-owner-warm-cache");
        IHotPathReadCache cache = services.ServiceProvider.GetRequiredService<IHotPathReadCache>();
        FindingsSnapshot? warm = await cache.GetOrCreateAsync<FindingsSnapshot>(
            HotPathCacheKeys.FindingsSnapshot(Scope, snapshot.FindingsSnapshotId),
            _ => throw new InvalidOperationException("The owner findings snapshot was not cached."), ct);
        Assert.Equal(snapshot.FindingsSnapshotId, Assert.IsType<FindingsSnapshot>(warm).FindingsSnapshotId);

        using (HttpResponseMessage deniedRead = await other.GetAsync(readUrl, ct))
            await VerifyDenialAsync("scope-other-read-denied", deniedRead);
        using (HttpResponseMessage deniedReplay = await other.PostAsJsonAsync(replayUrl, replayRequest, Json, ct))
            await VerifyDenialAsync("scope-other-replay-denied", deniedReplay);
        using (HttpResponseMessage deniedExport = await other.GetAsync(exportUrl, ct))
            await VerifyDenialAsync("scope-other-export-denied", deniedExport);
        using (HttpResponseMessage deniedCareerZip = await other.GetAsync(careerZipUrl, ct))
            await VerifyDenialAsync("scope-other-career-zip-denied", deniedCareerZip);

        async Task VerifyDenialAsync(string stage, HttpResponseMessage denied)
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, stage, HttpStatusCode.NotFound, denied);
            FocusedBoundaryTestEvidence.Stage(output, stage + "-payload");
            string detail = await denied.Content.ReadAsStringAsync(ct);
            Assert.DoesNotContain(protectedFinding.FindingId, detail, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(snapshot.FindingsSnapshotId.ToString("D"), detail, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Account, detail, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static async Task AddProjectInSameWorkspaceAsync(string connectionString, Guid projectId, CancellationToken ct)
    {
        await using SqlConnection connection = new(connectionString);
        await connection.OpenAsync(ct);
        await using SqlCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.Projects (Id, TenantId, WorkspaceId, Name, CreatedUtc, IsDeleted)
            VALUES (@projectId, @tenantId, @workspaceId, N'Warm-cache isolation control', SYSUTCDATETIME(), 0)
            """;
        command.Parameters.AddWithValue("@projectId", projectId);
        command.Parameters.AddWithValue("@tenantId", Scope.TenantId);
        command.Parameters.AddWithValue("@workspaceId", Scope.WorkspaceId);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
    }

    private sealed class WarmCacheSqlApiFactory() : ArchLucidApiFactory(sqlAuthorityStorage: true)
    {
        protected override void ApplySqlCatalogCustomSettings(Dictionary<string, string?> settings)
        {
            base.ApplySqlCatalogCustomSettings(settings);
            settings["Hosting:Role"] = "Api";
            settings["HotPathCache:Enabled"] = "true";
            settings["HotPathCache:Provider"] = "Memory";
            settings["HotPathCache:AbsoluteExpirationSeconds"] = "300";
        }
    }

    [SkippableFact]
    public async Task Missing_policy_required_inventory_fails_before_a_manifest_can_be_sealed()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);

        await RequireInventoryInPolicyAsync(client, ct);
        ArchitectureRequest request = CreateRequest("required");
        using HttpResponseMessage rejected = await client.PostArchitectureRequestForTestAsync(request, ct);

        string detail = await rejected.Content.ReadAsStringAsync(ct);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Contains("authority pipeline halts before decisioning", detail, StringComparison.OrdinalIgnoreCase);

        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        RunRecord header = Assert.Single(await runs.ListByProjectAsync(Scope, request.SystemName, 10, ct),
            run => run.ArchitectureRequestId == request.RequestId);
        // The stage transaction rolled back. An admitted run may remain, but not its evidence or seal.
        Assert.Null(header.FindingsSnapshotId);
        Assert.Null(header.GoldenManifestId);
        Assert.Null(header.ArtifactBundleId);
    }

    private static void RequireSql() =>
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

    internal static ArchitectureRequest CreateRequest(string suffix) => new()
    {
        RequestId = $"authority-evidence-{suffix}",
        SystemName = $"AuthorityEvidence-{suffix}",
        Description = "Review the synthetic Azure storage workload in this isolated evidence contract fixture.",
        Environment = "prod",
        CloudProvider = ArchLucid.Contracts.Common.CloudProvider.Azure,
        IntakeTransparencyTrail = new(),
    };

    private static async Task<(RunRecord Run, FindingsSnapshot Snapshot)> CreateAndReadSnapshotAsync(
        ArchLucidApiFactory factory, HttpClient client, string suffix, CancellationToken ct, ArchitectureRequest? request = null)
    {
        using HttpResponseMessage response = await client.PostArchitectureRequestForTestAsync(request ?? CreateRequest(suffix), ct);
        CreateRunResponseDto created = await response.ReadJsonForTestAsync<CreateRunResponseDto>(Json, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Guid runId = Guid.Parse(created.Run.RunId);

        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        RunRecord header = Assert.IsType<RunRecord>(await runs.GetByIdAsync(Scope, runId, ct));
        Guid snapshotId = Assert.IsType<Guid>(header.FindingsSnapshotId);
        IFindingsSnapshotRepository findings = services.ServiceProvider.GetRequiredService<IFindingsSnapshotRepository>();
        FindingsSnapshot snapshot = Assert.IsType<FindingsSnapshot>(await findings.GetByIdAsync(Scope, snapshotId, ct));
        Assert.Equal(runId, snapshot.RunId);
        Assert.Equal(snapshotId, snapshot.FindingsSnapshotId);
        Assert.Equal(header.GraphSnapshotId, snapshot.GraphSnapshotId);
        Assert.Equal(FindingsSnapshotGenerationStatus.Complete, snapshot.GenerationStatus);
        Assert.False(snapshot.CoverageOutputUnavailable);

        return (header, snapshot);
    }

    private static async Task<FindingsSnapshot> ReadPersistedSnapshotJsonAsync(
        ArchLucidApiFactory factory, RunRecord run, Guid snapshotId, CancellationToken ct)
    {
        // SQL's relational snapshot reader omits per-finding raw refs. Verify the refs in the
        // full snapshot copy written in the same transaction, bound to the already scoped run.
        await using SqlConnection connection = new(factory.SqlConnectionString);
        await connection.OpenAsync(ct);
        await using SqlCommand read = connection.CreateCommand();
        read.CommandText = """
            SELECT s.FindingsJson
            FROM dbo.FindingsSnapshots AS s
            INNER JOIN dbo.Runs AS r ON r.RunId = s.RunId AND r.FindingsSnapshotId = s.FindingsSnapshotId
            WHERE r.RunId = @runId AND s.FindingsSnapshotId = @snapshotId
                AND r.TenantId = @tenantId AND r.WorkspaceId = @workspaceId AND r.ScopeProjectId = @projectId
            """;
        read.Parameters.AddWithValue("@runId", run.RunId);
        read.Parameters.AddWithValue("@snapshotId", snapshotId);
        read.Parameters.AddWithValue("@tenantId", Scope.TenantId);
        read.Parameters.AddWithValue("@workspaceId", Scope.WorkspaceId);
        read.Parameters.AddWithValue("@projectId", Scope.ProjectId);
        string json = Assert.IsType<string>(await read.ExecuteScalarAsync(ct));
        FindingsSnapshot snapshot = JsonEntitySerializer.Deserialize<FindingsSnapshot>(json);
        Assert.Equal(run.RunId, snapshot.RunId);
        Assert.Equal(snapshotId, snapshot.FindingsSnapshotId);
        return snapshot;
    }

    private static PinnedEvidencePackageRow[] ReadPins(RunRecord header)
    {
        Assert.Equal(32, header.PinnedEvidencePackagePinsHashSha256?.Length);
        Assert.NotNull(header.PinnedEvidencePackagePinsJson);
        return JsonSerializer.Deserialize<PinnedEvidencePackageRow[]>(header.PinnedEvidencePackagePinsJson, Json)!;
    }

    private static async Task<CommitRunResponse> AssertVerifiedSealAsync(HttpClient client, RunRecord header, CancellationToken ct)
    {
        Assert.NotNull(header.GoldenManifestId);
        Assert.NotNull(header.DecisionTraceId);

        // Read back the existing seal without a helper that refreshes pins or an idempotency key.
        using HttpResponseMessage response = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(header.RunId.ToString("N")), null, ct);
        CommitRunResponse commit = await response.ReadJsonForTestAsync<CommitRunResponse>(Json, ct);
        Assert.Equal(header.RunId, Guid.Parse(commit.Manifest.RunId));
        Assert.Contains(commit.CommittedArtifactInventory, row => row.ArtifactName == "findings-snapshot");
        Assert.Contains(commit.CommittedArtifactInventory, row => row.ArtifactName == "decision-trace");
        return commit;
    }

    private static async Task<byte[]> ReadTraceExportAsync(HttpClient client, Guid runId, CancellationToken ct)
    {
        using HttpResponseMessage response = await client.GetAsync($"/v1/architecture/review/{runId:D}/review-trail/export", ct);
        await response.EnsureSuccessForTestAsync();
        using var zip = new ZipArchive(new MemoryStream(await response.Content.ReadAsByteArrayAsync(ct), writable: false));
        var entry = Assert.IsType<ZipArchiveEntry>(zip.GetEntry("decision-traces.json"));
        await using Stream source = entry.Open();
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, ct);
        byte[] data = buffer.ToArray();
        Assert.NotEmpty(data);
        using JsonDocument parsed = JsonDocument.Parse(data);
        Assert.NotEqual(JsonValueKind.Null, parsed.RootElement.ValueKind);
        return data;
    }

    private static async Task RequireInventoryInPolicyAsync(HttpClient client, CancellationToken ct)
    {
        using HttpResponseMessage created = await client.PostAsJsonAsync("/v1/policy-packs", new
        {
            name = "Authority cohort required inventory",
            description = "Synthetic test policy",
            packType = "ProjectCustom",
            initialContentJson = """{"requiredEngineTypes":["azure-inventory-security-baseline"]}""",
        }, Json, ct);
        PolicyPack pack = await created.ReadJsonForTestAsync<PolicyPack>(Json, ct);
        using HttpResponseMessage assigned = await client.PostAsJsonAsync($"/v1/policy-packs/{pack.PolicyPackId:D}/assign",
            new { version = "1.0.0", isPinned = true }, Json, ct);
        PolicyPackAssignment assignment = await assigned.ReadJsonForTestAsync<PolicyPackAssignment>(Json, ct);
        Assert.True(assignment.IsEnabled);
        Assert.Equal(pack.PolicyPackId, assignment.PolicyPackId);
        Assert.Equal("1.0.0", assignment.PolicyPackVersion);
    }

    internal static async Task<Guid> UploadInventoryAsync(HttpClient client, CancellationToken ct,
        bool includePublicIp = false, bool newerCapture = false, bool publicNetworkDisabled = false,
        bool includeAppService = false, bool includeSqlDatabase = false)
    {
        using MemoryStream stream = new();
        stream.Write(AzureExtractorTestZipBuilder.BuildValidZip(includeManifest: true));
        stream.Position = 0;
        using (ZipArchive archive = new(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            ZipArchiveEntry manifestEntry = archive.GetEntry("manifest.json")!;
            JsonNode manifest;
            using (Stream source = manifestEntry.Open())
                manifest = JsonNode.Parse(source)!;
            manifest["collectionTimestamp"] = DateTimeOffset.UtcNow.AddMinutes(newerCapture ? -1 : -2).ToString("O");

            ReplaceEntry(archive, "manifest.json", manifest.ToJsonString());
            Dictionary<string, object> storageProperties = new() { ["allowBlobPublicAccess"] = true };
            if (publicNetworkDisabled)
                storageProperties["publicNetworkAccess"] = "Disabled";
            List<object> resources =
            [
                new
                {
                    resourceType = "Microsoft.Storage/storageAccounts", resourceId = Account,
                    name = "cohortstorage", location = "eastus", resourceGroup = "rg",
                    properties = storageProperties,
                },
            ];
            if (includePublicIp)
            {
                resources.Add(new
                {
                    resourceType = "Microsoft.Network/publicIPAddresses",
                    resourceId = Account[..Account.IndexOf("/providers/", StringComparison.Ordinal)]
                        + "/providers/Microsoft.Network/publicIPAddresses/old-address",
                    name = "old-address", location = "eastus", resourceGroup = "rg",
                    properties = new { publicIPAllocationMethod = "Static" },
                });
            }
            if (includeAppService)
                resources.Add(new
                {
                    resourceType = "Microsoft.Web/sites", resourceId = AppService,
                    name = "cohortapp", location = "eastus", resourceGroup = "rg",
                    properties = new { httpsOnly = true },
                });
            if (includeSqlDatabase)
                resources.Add(new
                {
                    resourceType = "Microsoft.Sql/servers/databases", resourceId = SqlDatabase,
                    name = "cohortdb", location = "eastus", resourceGroup = "rg",
                    properties = new { status = "Online" },
                });
            ReplaceEntry(archive, "resources.json", JsonSerializer.Serialize(resources));
        }

        using MultipartFormDataContent form = new();
        using ByteArrayContent zip = new(stream.ToArray());
        zip.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        form.Add(zip, "file", "authority-cohort-inventory.zip");
        using HttpResponseMessage response = await client.PostAsync("/v1/azure-extractor/upload", form, ct);
        await response.EnsureSuccessForTestAsync();
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        using JsonDocument accepted = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return accepted.RootElement.GetProperty("packageId").GetGuid();
    }

    private static void ReplaceEntry(ZipArchive archive, string name, string contents)
    {
        archive.GetEntry(name)!.Delete();
        using StreamWriter writer = new(archive.CreateEntry(name).Open());
        writer.Write(contents);
    }
}
