using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Application.Drafts;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.User;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Persistence.Queries;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Data.SqlClient;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests.Security;

/// <summary>
///     Tenant B must not see tenant A's audit rows or sealed downloads through the SQL-backed HTTP stack.
/// </summary>
[Trait("Category", "Slow")]
[Collection("ArchLucidEnvMutation")]
public sealed class AuditExportTenantIsolationIntegrationTests(ITestOutputHelper output)
{
    private const string SqlExplicitUnavailable =
        "TB-295 audit export isolation tests: set "
        + TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable
        + " or "
        + TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable
        + " to a reachable SQL instance.";

    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid WorkspaceB = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid ProjectB = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(null) },
    };

    [SkippableFact]
    public async Task Tenant_b_audit_list_take_200_excludes_tenant_a_run_id_sql_tb295()
    {
        Skip.IfNot(AuditTrailCommitIntegrityIntegrationTestsHelpers.IsSqlReachable(), SqlExplicitUnavailable);

        GreenfieldSqlIntegrationWarmup.Shared.SkipIfShardWarmupAlreadyTimedOut();

        await using IdorGreenfieldSqlApiFactory factory = new();
        Guid runGuid = await SeedTenantACommittedRunAsync(factory);

        using HttpClient clientB = factory.CreateClient();
        WireScope(clientB, TenantB, WorkspaceB, ProjectB);

        HttpResponseMessage list = await clientB.GetAsync("/v1/audit?take=200");
        await list.EnsureSuccessForTestAsync();

        string json = await list.Content.ReadAsStringAsync();
        json.Should().NotContain(runGuid.ToString("D"), because: "tenant B audit list must not include tenant A run id");
    }

    [SkippableFact]
    public async Task Tenant_b_audit_csv_export_excludes_tenant_a_run_id_sql_tb295()
    {
        Skip.IfNot(AuditTrailCommitIntegrityIntegrationTestsHelpers.IsSqlReachable(), SqlExplicitUnavailable);

        GreenfieldSqlIntegrationWarmup.Shared.SkipIfShardWarmupAlreadyTimedOut();

        await using IdorGreenfieldSqlApiFactory factory = new();
        Guid runGuid = await SeedTenantACommittedRunAsync(factory);

        using HttpClient clientB = factory.CreateClient();
        WireScope(clientB, TenantB, WorkspaceB, ProjectB);

        HttpResponseMessage export = await clientB.GetAsync($"/v1/audit/export/csv?runId={runGuid:D}&maxRows=500");
        await export.EnsureSuccessForTestAsync();

        string csv = await export.Content.ReadAsStringAsync();
        csv.Should().NotContain(runGuid.ToString("D"), because: "tenant B CSV export must not leak tenant A run id filter results");
    }

    [SkippableFact]
    public async Task Copying_sealed_review_download_links_cannot_cross_tenant_scope()
    {
        Skip.IfNot(AuditTrailCommitIntegrityIntegrationTestsHelpers.IsSqlReachable(), SqlExplicitUnavailable);
        GreenfieldSqlIntegrationWarmup.Shared.SkipIfShardWarmupAlreadyTimedOut();

        FocusedBoundaryTestEvidence.Stage(output, "seed-sealed-review");
        await using SealedReviewExportSqlApiFactory factory = new();
        using HttpClient owner = factory.CreateClient();
        WireScope(owner, ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);
        // The disposable host runs simulated engines. Exercise a sealed rehearsal export without disabling any career gate.
        using HttpResponseMessage posture = await owner.PutAsJsonAsync(
            "/v1/user/preferences/working-career-rehearsal-door",
            new SetWorkingCareerRehearsalDoorRequest { Door = WorkingCareerRehearsalDoorValues.Rehearsal });
        Assert.Equal(HttpStatusCode.NoContent, posture.StatusCode);
        Guid review = await SeedDownloadableSealedReviewAsync(factory, owner);
        // Read the sealed SQL review through the production API before attempting downloads.
        using HttpResponseMessage detail = await owner.GetAsync($"/v1/runs/{review:D}");
        RunDetailDto stored = await detail.ReadJsonForTestAsync<RunDetailDto>(JsonOptions);
        Assert.NotNull(stored.GoldenManifest);
        Assert.Equal(WorkingCareerRehearsalDoorValues.Rehearsal, stored.Run.WorkingCareerRehearsalDoor);
        Assert.NotNull(stored.Run.ExecutePostureCapturedUtc);
        RunFindingCoverageSummary coverage = Assert.IsType<RunFindingCoverageSummary>(stored.FindingCoverageSummary);
        Assert.True(coverage.EnginesSucceeded >= InsightDensityMeasurementFloorPresenter.CareerExportMeasurementFloorMinEngines,
            $"The sealed test review only measured {coverage.EnginesSucceeded} finding engines.");
        using HttpResponseMessage eligible = await owner.GetAsync($"/v1/architecture/review/{review:D}/exports");
        await eligible.EnsureSuccessForTestAsync();

        // A later preference must not change the posture already bound to the sealed review.
        using HttpResponseMessage changedPreference = await owner.PutAsJsonAsync(
            "/v1/user/preferences/working-career-rehearsal-door",
            new SetWorkingCareerRehearsalDoorRequest { Door = WorkingCareerRehearsalDoorValues.Career });
        Assert.Equal(HttpStatusCode.NoContent, changedPreference.StatusCode);
        using HttpClient other = factory.CreateClient();
        WireScope(other, TenantB, WorkspaceB, ProjectB);

        foreach ((string kind, string url, string mediaType) in new[]
                 {
                     ("docx", $"/v1/runs/{review:D}/export/docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
                     ("packet", $"/v1/pilots/runs/{review:D}/sponsor-review-packet", "text/markdown"),
                 })
        {
            FocusedBoundaryTestEvidence.Stage(output, $"{kind}-owner");
            using HttpResponseMessage allowed = await owner.GetAsync(url);
            FocusedBoundaryTestEvidence.ExpectStatus(output, $"{kind}-owner", HttpStatusCode.OK, allowed);
            FocusedBoundaryTestEvidence.Stage(output, $"{kind}-payload");
            Assert.Equal(mediaType, allowed.Content.Headers.ContentType?.MediaType);
            if (kind == "docx")
            {
                using MemoryStream bytes = new(await allowed.Content.ReadAsByteArrayAsync());
                using ZipArchive zip = new(bytes, ZipArchiveMode.Read);
                Assert.NotNull(zip.GetEntry("word/document.xml"));
            }
            else
            {
                Assert.NotEmpty((await allowed.Content.ReadAsStringAsync()).Trim());
            }

            FocusedBoundaryTestEvidence.Stage(output, $"{kind}-foreign");
            using HttpResponseMessage rejected = await other.GetAsync(url);
            FocusedBoundaryTestEvidence.ExpectStatus(output, $"{kind}-foreign", HttpStatusCode.NotFound, rejected);
            FocusedBoundaryTestEvidence.Stage(output, $"{kind}-foreign-problem");
            rejected.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        }
    }

    [SkippableFact]
    public async Task Tenant_b_audit_search_by_tenant_a_run_id_returns_empty_items_sql_tb295()
    {
        Skip.IfNot(AuditTrailCommitIntegrityIntegrationTestsHelpers.IsSqlReachable(), SqlExplicitUnavailable);

        GreenfieldSqlIntegrationWarmup.Shared.SkipIfShardWarmupAlreadyTimedOut();

        await using IdorGreenfieldSqlApiFactory factory = new();
        Guid runGuid = await SeedTenantACommittedRunAsync(factory);

        using HttpClient clientB = factory.CreateClient();
        WireScope(clientB, TenantB, WorkspaceB, ProjectB);

        HttpResponseMessage search = await clientB.GetAsync($"/v1/audit/search?runId={runGuid:D}&take=200");
        await search.EnsureSuccessForTestAsync();

        CursorPagedResponse<AuditEvent>? page =
            await search.Content.ReadFromJsonAsync<CursorPagedResponse<AuditEvent>>(JsonOptions);

        page.Should().NotBeNull();
        page!.Items.Should().BeEmpty(because: "tenant B scoped audit search must not return tenant A run events");
    }

    private static async Task<Guid> SeedDownloadableSealedReviewAsync(SealedReviewExportSqlApiFactory factory, HttpClient owner)
    {
        await GreenfieldSqlIntegrationWarmup.WarmArchitectureRequestHostAsync(owner);
        await EnsureAlternateTenantAndWorkspaceAsync(factory.SqlConnectionString, TenantB, WorkspaceB, ProjectB);

        // Only an admitted draft carries its asserted intake into the persisted verdict.
        const string draftRoot = "/v1/architecture/draft";
        using HttpResponseMessage create = await owner.PostAsJsonAsync(draftRoot, new CreateDraftRequest
        {
            FreeTextIntent = "Design an internal Azure document search application with private SQL, managed identity, and Microsoft Entra authentication.",
            SystemName = "Sealed review scope fixture",
        });
        DraftRequestResponse draft = await create.ReadJsonForTestAsync<DraftRequestResponse>(JsonOptions);
        string path = $"{draftRoot}/{draft.DraftId:D}";
        using HttpResponseMessage update = await owner.PatchAsJsonAsync(path, new
        {
            expectedUpdatedUtc = draft.UpdatedUtc,
            businessOutcome = "Let authorized employees find internal documents without broadening access.",
            actorSet = new
            {
                actors = new[]
                {
                    new { label = "Document reader", kind = "Human", trustOrigin = "Internal", contract = "Sync", origin = "Asserted", confidence = 100 },
                },
            },
        });
        await update.EnsureSuccessForTestAsync();
        using HttpResponseMessage admit = await owner.PostAsync($"{path}/admit", null);
        Assert.True((await admit.ReadJsonForTestAsync<DraftAdmissionResponse>(JsonOptions)).Admitted);
        using HttpResponseMessage questions = await owner.GetAsync($"{path}/questions");
        DraftQuestionsResponse questionSet = await questions.ReadJsonForTestAsync<DraftQuestionsResponse>(JsonOptions);
        foreach (DraftElicitationQuestion question in questionSet.Selection.PendingMustQuestions)
        {
            string answer = question.QuestionKey switch
            {
                DraftIntakeQuestionKeys.CloudTarget => "Azure",
                "l0.actor.additional-kinds" => "No additional actor kinds.",
                "l0.pillar.reliability" => "Restore within one business day, with daily backups.",
                "l0.pillar.security" => "Internal documents are restricted to authenticated employees.",
                "l0.pillar.cost" => "Use consumption pricing and monitor monthly costs.",
                "l0.pillar.operations" => "The application team monitors errors and access audit events.",
                "l0.pillar.performance" => "Serve 100 concurrent readers with a two-second response target.",
                "l0.pillar.sustainability" => "Scale down when idle and keep audit events for 90 days.",
                _ => throw new InvalidOperationException("The sealed review fixture has an unexpected required question."),
            };
            using HttpResponseMessage answered = await owner.PostAsJsonAsync($"{path}/answer",
                new AnswerDraftQuestionRequest { QuestionKey = question.QuestionKey, Answer = answer });
            await answered.EnsureSuccessForTestAsync();
        }

        using HttpResponseMessage submitted = await owner.PostAsJsonAsync($"{path}/submit", new { });
        SubmitDraftResponse run = await submitted.ReadJsonForTestAsync<SubmitDraftResponse>(JsonOptions);
        await ArchitectureRequestConcurrencyTestSupport.PostExecuteWithGreenfieldTransientRetryAsync(owner, run.RunId);
        await GreenfieldCommittedRunReadinessPoll.WaitUntilRunManifestReadableForCommitAsync(owner, run.RunId);
        using HttpResponseMessage current = await owner.GetRunHttpAsync(run.RunId);
        GetRunResponseDto state = await current.ReadJsonForTestAsync<GetRunResponseDto>(JsonOptions);
        // The authority pipeline can publish the seal itself. Finalize only a staged run.
        if (state.Run.Status != "Committed")
            await ArchitectureRequestConcurrencyTestSupport.PostCommitWithGreenfieldTransientRetryAsync(owner, run.RunId);

        await GreenfieldCommittedRunReadinessPoll.WaitUntilCommittedRunDetailReadableAsync(owner, run.RunId);
        return Guid.Parse(run.RunId);
    }

    private static async Task<Guid> SeedTenantACommittedRunAsync(IdorGreenfieldSqlApiFactory factory)
    {
        using (HttpClient primer = factory.CreateClient())
        {
            IntegrationTestBase.WireDefaultSqlIntegrationScopeHeaders(primer);
            await GreenfieldSqlIntegrationWarmup.WarmArchitectureRequestHostAsync(primer);
        }

        await EnsureAlternateTenantAndWorkspaceAsync(factory.SqlConnectionString, TenantB, WorkspaceB, ProjectB);

        SecurityCommittedRunSeed.Result seed =
            await SecurityCommittedRunSeed.SeedCommittedRunOnWarmFactoryAsync(factory);

        using HttpClient clientA = factory.CreateClient();
        WireScope(clientA, ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);

        HttpResponseMessage search = await clientA.GetAsync($"/v1/audit/search?runId={seed.RunGuid:D}&take=50");
        await search.EnsureSuccessForTestAsync();
        string json = await search.Content.ReadAsStringAsync();
        json.Should().Contain(AuditEventTypes.RunCompleted, because: "seed must produce durable audit rows for tenant A");

        return seed.RunGuid;
    }

    private static void WireScope(HttpClient client, Guid tenantId, Guid workspaceId, Guid projectId)
    {
        client.DefaultRequestHeaders.Remove("x-tenant-id");
        client.DefaultRequestHeaders.Remove("x-workspace-id");
        client.DefaultRequestHeaders.Remove("x-project-id");
        _ = client.DefaultRequestHeaders.TryAddWithoutValidation("x-tenant-id", tenantId.ToString("D"));
        _ = client.DefaultRequestHeaders.TryAddWithoutValidation("x-workspace-id", workspaceId.ToString("D"));
        _ = client.DefaultRequestHeaders.TryAddWithoutValidation("x-project-id", projectId.ToString("D"));
    }

    private static async Task EnsureAlternateTenantAndWorkspaceAsync(
        string connectionString,
        Guid tenantId,
        Guid workspaceId,
        Guid defaultProjectId)
    {
        await using SqlConnection connection = new(connectionString);
        await connection.OpenAsync();

        await using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText =
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.Tenants WHERE Id = @Tid)
                INSERT INTO dbo.Tenants (Id, Name, Slug, Tier, EntraTenantId)
                VALUES (@Tid, N'Tenant audit export B', N'tenant-audit-export-b', N'Standard', NULL);
            IF NOT EXISTS (SELECT 1 FROM dbo.TenantWorkspaces WHERE Id = @Wid)
                INSERT INTO dbo.TenantWorkspaces (Id, TenantId, Name, DefaultProjectId)
                VALUES (@Wid, @Tid, N'Workspace B', @Pid);
            IF OBJECT_ID(N'dbo.Projects', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM dbo.Projects WHERE Id = @Pid)
                INSERT INTO dbo.Projects (Id, TenantId, WorkspaceId, Name, CreatedUtc, IsDeleted)
                VALUES (@Pid, @Tid, @Wid, N'default', SYSUTCDATETIME(), 0);
            """;
        cmd.Parameters.AddWithValue("@Tid", tenantId);
        cmd.Parameters.AddWithValue("@Wid", workspaceId);
        cmd.Parameters.AddWithValue("@Pid", defaultProjectId);
        _ = await cmd.ExecuteNonQueryAsync();
    }
}
