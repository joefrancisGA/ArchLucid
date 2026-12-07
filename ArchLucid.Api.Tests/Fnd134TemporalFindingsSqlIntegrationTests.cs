using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ArchLucid.Api.Tests.Billing;
using ArchLucid.Application.Exports;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Manifest;
using ArchLucid.Persistence.Governance;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.TestSupport;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
[Collection("ArchLucidEnvMutation")]
public sealed class Fnd134TemporalFindingsSqlIntegrationTests
{
    private const string ManifestVersion = "1.0";
    private const string HeldId = "fnd134-held";
    private const string ControlId = "fnd134-control";
    private const string AlternateId = "fnd134-alternate-only";
    private static readonly GreenfieldIntegrationTenantScope.Scope Project = new(
        ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);

    [SkippableFact]
    public async Task Mounted_findings_and_csv_use_the_pinned_sql_temporal_hold()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using var budget = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        CancellationToken ct = budget.Token;
        await using var host = new TemporalFindingsFactory();
        await host.InitializeAsync();
        var sibling = Project with { ProjectId = Guid.NewGuid() };
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(host.SqlConnectionString, Project, ct);
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(host.SqlConnectionString, sibling, ct);

        Guid pinnedSnapshot = Guid.Empty;
        Guid contextSnapshot = Guid.Empty;
        DateTime pinnedAt = default;
        Guid run = await AdvisoryIntegrationSeed.SeedDefaultScopeAuthorityRunAsync(host.Services, ct,
            pinTemporalSnapshotChain: true,
            configureGraph: (header, _) => header.CurrentManifestVersion = ManifestVersion,
            configureManifest: (manifest, hasher) =>
            {
                Assert.Equal(pinnedSnapshot, manifest.FindingsSnapshotId);
                var verdict = new FeasibilityVerdict
                {
                    Kind = FeasibilityVerdictKind.Feasible,
                    Summary = "Synthetic committed temporal export fixture.",
                };
                manifest.FeasibilityVerdict = verdict;
                manifest.Decisions = [new ResolvedArchitectureDecision
                {
                    DecisionId = "fnd134-historical", Category = "Security", Title = "Committed historical choice",
                    SelectedOption = "retain", Rationale = "Keep the original decision record.", Confidence = 75,
                    SupportingFindingIds = [HeldId, ControlId],
                }];
                manifest.CommittedDecisionReceiptHashSha256 = DecisionReceiptComposer.BuildForRun(
                    manifest.RunId, verdict, hasher.ComputeHash(manifest), ManifestVersion).ReceiptHashSha256;
            },
            configureFindings: snapshot =>
            {
                pinnedSnapshot = snapshot.FindingsSnapshotId;
                contextSnapshot = snapshot.ContextSnapshotId;
                pinnedAt = snapshot.CreatedUtc;
                snapshot.Findings = [NewFinding(HeldId, held: true), NewFinding(ControlId, held: false)];
            });
        Assert.NotEqual(Guid.Empty, pinnedSnapshot);

        // A newer snapshot for the same run has opposite holds. Reading it instead of the
        // manifest pin would omit the control and disclose the original held finding.
        using (IServiceScope storage = host.Services.CreateScope())
        {
            var scope = new ScopeContext { TenantId = Project.TenantId, WorkspaceId = Project.WorkspaceId, ProjectId = Project.ProjectId };
            await CompleteSeededAuthorityRunAsync(storage.ServiceProvider, scope, run, pinnedAt, ct);

            Guid alternateGraph = Guid.NewGuid();
            await storage.ServiceProvider.GetRequiredService<IGraphSnapshotRepository>().SaveAsync(
                new GraphSnapshot
                {
                    GraphSnapshotId = alternateGraph,
                    ContextSnapshotId = contextSnapshot,
                    RunId = run,
                    CreatedUtc = pinnedAt.AddMinutes(1),
                }, ct);
            await storage.ServiceProvider.GetRequiredService<IFindingsSnapshotRepository>().SaveAsync(
                new FindingsSnapshot
                {
                    FindingsSnapshotId = Guid.NewGuid(),
                    ContextSnapshotId = contextSnapshot,
                    GraphSnapshotId = alternateGraph,
                    RunId = run,
                    CreatedUtc = pinnedAt.AddMinutes(1),
                    Findings = [NewFinding(HeldId, held: false), NewFinding(ControlId, held: true),
                        NewFinding(AlternateId, held: false)],
                }, ct);
        }

        using (IServiceScope governance = host.Services.CreateScope())
        {
            var register = governance.ServiceProvider.GetRequiredService<IArchitectureDecisionRegisterQuery>();
            var history = await register.ListAsync(Project.TenantId, Project.WorkspaceId, Project.ProjectId, 20, null, ct);
            var decision = Assert.Single(history, row => row.RunId == run && row.DecisionId == "fnd134-historical");
            Assert.Equal(pinnedSnapshot, decision.FindingsSnapshotId);
            Assert.Equal(75d, decision.Confidence);
            Assert.Equal([HeldId, ControlId], decision.SupportingFindingIds);
            Assert.Equal([HeldId], decision.TemporallyHeldSupportingFindingIds);
            var foreignHistory = await register.ListAsync(Project.TenantId, Project.WorkspaceId, sibling.ProjectId, 20, null, ct);
            Assert.DoesNotContain(foreignHistory, row => row.RunId == run);
        }

        using HttpClient reader = CreateReader(host, Project);
        using HttpResponseMessage registerResponse = await reader.GetAsync($"/v1/governance/decision-register?projectId={Project.ProjectId:D}&maxRows=20", ct);
        await registerResponse.EnsureSuccessForTestAsync();
        using var registerWire = JsonDocument.Parse(await registerResponse.Content.ReadAsStringAsync(ct));
        var historical = Assert.Single(registerWire.RootElement.GetProperty("decisions").EnumerateArray(),
            row => row.GetProperty("decisionId").GetString() == "fnd134-historical");
        Assert.Equal(pinnedSnapshot, historical.GetProperty("findingsSnapshotId").GetGuid());
        Assert.Equal(HeldId, Assert.Single(historical.GetProperty("temporallyHeldSupportingFindingIds").EnumerateArray()).GetString());
        string findingsRoute = $"/v1/architecture/review/{run:D}/findings";
        string listRoute = findingsRoute + "?orderBy=sortOrder&take=10";
        string exportRoute = findingsRoute + "/export/csv";
        using HttpResponseMessage list = await reader.GetAsync(listRoute, ct);
        await list.EnsureSuccessForTestAsync();
        using var wire = JsonDocument.Parse(await list.Content.ReadAsStringAsync(ct));
        Assert.Equal(run, wire.RootElement.GetProperty("runId").GetGuid());
        Assert.Equal(pinnedSnapshot, wire.RootElement.GetProperty("findingsSnapshotId").GetGuid());
        Assert.False(wire.RootElement.GetProperty("hasMore").GetBoolean());
        JsonElement[] rows = wire.RootElement.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(2, rows.Length);
        var held = Assert.Single(rows, row => row.GetProperty("findingId").GetString() == HeldId);
        var control = Assert.Single(rows, row => row.GetProperty("findingId").GetString() == ControlId);
        Assert.Equal("incompatible", held.GetProperty("temporalConclusionHold").GetString());
        Assert.Equal(JsonValueKind.Null, control.GetProperty("temporalConclusionHold").ValueKind);

        using HttpResponseMessage export = await reader.GetAsync(exportRoute, ct);
        await export.EnsureSuccessForTestAsync();
        Assert.Equal("text/csv", export.Content.Headers.ContentType?.MediaType);
        string csv = await export.Content.ReadAsStringAsync(ct);
        Assert.Contains("Findings with unresolved or incompatible evidence timing were omitted", csv, StringComparison.Ordinal);
        Assert.DoesNotContain(HeldId, csv, StringComparison.Ordinal);
        Assert.Single(csv.Split('\n'), line => line.StartsWith(ControlId + ",", StringComparison.Ordinal));

        foreach (string route in new[] { findingsRoute, "/v1/findings" })
        {
            foreach (string payload in new[] { "", "?includeTypedPayload=false" })
            {
                await AssertInspectAsync(reader, $"{route}/{HeldId}/inspect{payload}", HeldId, "incompatible", ct);
                await AssertInspectAsync(reader, $"{route}/{ControlId}/inspect{payload}", ControlId, null, ct);
            }
            using HttpResponseMessage absent = await reader.GetAsync($"{route}/{AlternateId}/inspect", ct);
            Assert.Equal(HttpStatusCode.NotFound, absent.StatusCode);
        }

        using HttpClient wrongProject = CreateReader(host, sibling);
        foreach (string path in new[] { listRoute, exportRoute, $"{findingsRoute}/{HeldId}/inspect", $"/v1/findings/{HeldId}/inspect" })
        {
            using HttpResponseMessage denied = await wrongProject.GetAsync(path, ct);
            Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        }
    }

    [SkippableFact]
    public async Task Independently_sealed_correction_does_not_replace_the_original_temporal_hold()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using var budget = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        CancellationToken ct = budget.Token;
        await using var host = new TemporalFindingsFactory();
        await host.InitializeAsync();
        var sibling = Project with { ProjectId = Guid.NewGuid() };
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(host.SqlConnectionString, Project, ct);
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(host.SqlConnectionString, sibling, ct);
        var scope = new ScopeContext { TenantId = Project.TenantId, WorkspaceId = Project.WorkspaceId, ProjectId = Project.ProjectId };
        var key = ProjectScopeKey.From(scope);
        var foreignKey = ProjectScopeKey.Create(sibling.TenantId, sibling.WorkspaceId, sibling.ProjectId);

        var original = await ReadSealAsync(await SeedAsync(held: true));
        var corrected = await ReadSealAsync(await SeedAsync(held: false));
        Assert.NotEqual(original.ManifestId, corrected.ManifestId);
        Assert.NotEqual(original.FindingsSnapshotId, corrected.FindingsSnapshotId);
        using (var storage = host.Services.CreateScope())
        {
            await CompleteSeededAuthorityRunAsync(storage.ServiceProvider, scope, original.RunId, original.CreatedUtc, ct);
            await CompleteSeededAuthorityRunAsync(storage.ServiceProvider, scope, corrected.RunId, corrected.CreatedUtc, ct);
        }

        // The owned fixture binds the actual seal digests into a synthetic approval.
        // It does not create an approval or publish a successor in a deployed system.
        var comparison = new HistoricalCampaignCoordinator.CorrectionComparison(
            original.ManifestId, original.ManifestHash, corrected.ManifestId, corrected.ManifestHash,
            "synthetic:sql-temporal-correction", [], ["authority"], TimeProvider.System.GetUtcNow(), Guid.NewGuid());
        var link = new HistoricalCorrectionChainProjection.Link(key, original.ManifestHash, comparison);
        var stale = link with { PredecessorContentSha256 = corrected.ManifestHash };
        var foreign = link with { Scope = foreignKey };
        var selected = HistoricalCorrectionChainProjection.Project(key, original.ManifestId, original.ManifestHash,
            [foreign, link], coverageComplete: true);
        Assert.Equal(corrected.ManifestId, selected.Latest);
        var refused = HistoricalCorrectionChainProjection.Project(key, original.ManifestId, original.ManifestHash,
            [link, stale], coverageComplete: true);
        Assert.Equal(HistoricalCorrectionChainProjection.State.Ambiguous, refused.Status);
        Assert.Null(refused.Latest);

        using HttpClient reader = CreateReader(host, Project);
        using HttpClient wrongProject = CreateReader(host, sibling);
        string originalPath = $"/v1/architecture/review/{original.RunId:D}/findings/{HeldId}/inspect";
        string correctedPath = $"/v1/architecture/review/{corrected.RunId:D}/findings/{HeldId}/inspect";
        await AssertInspectAsync(reader, correctedPath, HeldId, null, ct);
        await AssertInspectAsync(reader, originalPath, HeldId, "incompatible", ct);
        using HttpResponseMessage denied = await wrongProject.GetAsync(correctedPath, ct);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        var reread = await ReadSealAsync(original.RunId);
        Assert.Equal(original.ManifestHash, reread.ManifestHash);
        Assert.Equal(original.FindingsSnapshotId, reread.FindingsSnapshotId);

        Task<Guid> SeedAsync(bool held) => AdvisoryIntegrationSeed.SeedDefaultScopeAuthorityRunAsync(
            host.Services, ct, pinTemporalSnapshotChain: true,
            configureFindings: snapshot => snapshot.Findings = [NewFinding(HeldId, held)]);

        async Task<ManifestDocument> ReadSealAsync(Guid runId)
        {
            using var storage = host.Services.CreateScope();
            var provider = storage.ServiceProvider;
            var run = await provider.GetRequiredService<IRunRepository>().GetByIdAsync(scope, runId, ct);
            Assert.NotNull(run);
            var seal = await provider.GetRequiredService<IGoldenManifestRepository>().GetByIdAsync(
                scope, Assert.IsType<Guid>(run.GoldenManifestId), ct);
            Assert.NotNull(seal);
            Assert.Equal(runId, seal.RunId);
            Assert.Equal(provider.GetRequiredService<IManifestHashService>().ComputeHash(seal), seal.ManifestHash);
            return seal;
        }
    }

    private static async Task CompleteSeededAuthorityRunAsync(
        IServiceProvider provider, ScopeContext scope, Guid runId, DateTime completedAt, CancellationToken ct)
    {
        var runRepository = provider.GetRequiredService<IRunRepository>();
        var header = await runRepository.GetByIdAsync(scope, runId, ct);
        Assert.NotNull(header);
        Assert.NotNull(header.GoldenManifestId);
        header.LegacyRunStatus = nameof(ArchitectureRunStatus.Committed);
        header.CompletedUtc = completedAt;
        await runRepository.UpdateAsync(header, ct);
        var stages = provider.GetRequiredService<IRunStageOutcomesRepository>();
        DateTime stageStart = completedAt.AddSeconds(-AuthorityPipelineStageNames.Sequence.Length);
        foreach (string stage in AuthorityPipelineStageNames.Sequence)
        {
            await stages.RecordStageStartedAsync(runId, stage, stageStart, ct);
            stageStart = stageStart.AddSeconds(1);
            await stages.RecordStageCompletedAsync(runId, stage, AuthorityPipelineStageNames.SucceededOutcomeStatus, stageStart, ct);
        }
    }

    private static async Task AssertInspectAsync(HttpClient client, string path, string id, string? expectedHold, CancellationToken ct)
    {
        using HttpResponseMessage response = await client.GetAsync(path, ct);
        await response.EnsureSuccessForTestAsync();
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var row = payload.RootElement;
        Assert.Equal(id, row.GetProperty("findingId").GetString());
        Assert.Equal(expectedHold, row.TryGetProperty("temporalConclusionHold", out var hold) ? hold.GetString() : null);
        if (expectedHold is not null)
            Assert.True(!row.TryGetProperty("trustLabel", out var label) || label.ValueKind == JsonValueKind.Null);
    }

    private static Finding NewFinding(string id, bool held)
    {
        var finding = new Finding
        {
            FindingId = id,
            FindingType = "PolicyViolation",
            Category = "Security",
            EngineType = "AuthorityRule",
            Title = id,
            Rationale = "Synthetic mounted temporal compatibility fixture.",
            Severity = FindingSeverity.Error,
            Classification = FindingClassification.DecisionGradeFinding,
        };
        if (held)
            finding.Properties[FindingTemporalConclusionHold.PropertyKey] = "incompatible";
        return finding;
    }

    private static HttpClient CreateReader(TemporalFindingsFactory host, GreenfieldIntegrationTenantScope.Scope project)
    {
        HttpClient client = host.CreateClient();
        GreenfieldIntegrationTenantScope.WireScope(client, project);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(File.ReadAllText(host.PrivatePemPath),
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "FND134 reader", [ArchLucidRoles.Reader], project.TenantId, project.WorkspaceId, project.ProjectId,
                Guid.NewGuid()));
        return client;
    }

    private sealed class TemporalFindingsFactory : BillingCheckoutEndToEndSqlJwtFactoryBase
    {
        protected override IReadOnlyDictionary<string, string?> GetBillingConfiguration() =>
            new Dictionary<string, string?> { ["Hosting:Role"] = "Api" };
    }
}
