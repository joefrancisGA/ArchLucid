using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.ProblemDetails;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;
using ArchLucid.TestSupport;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

using Xunit.Abstractions;

using IFindingsOrchestrator = ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
[Collection("ArchLucidEnvMutation")]
public sealed class PreSealFindingConflictSqlIntegrationTests(ITestOutputHelper output)
{
    [SkippableFact]
    public async Task Draft_scorecard_reason_blocks_readiness_and_finalize_without_sealing()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable)) &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable)) &&
            !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        const string scorecardReason = "1 unresolved blocking finding still need disposition.";
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(6));
        CancellationToken ct = budget.Token;
        await using ReviewFactory host = new(enableScorecard: true);
        host.Fixture.IncludeBlockingScorecardFinding = true;
        using HttpClient reviewer = await host.CreateBoundedClientAsync();
        reviewer.DefaultRequestHeaders.Authorization = new("Bearer", host.Token());
        using HttpResponseMessage admit = await reviewer.PostAsJsonAsync("/v1/architecture/request/async",
            TestRequestFactory.CreateArchitectureRequest(TestRequestIds.ForScenario("SQL-PRESEAL-SCORECARD")), ct);
        Assert.True(admit.StatusCode == HttpStatusCode.Accepted, await admit.Content.ReadAsStringAsync(ct));
        string operation = admit.Headers.Location?.OriginalString.Split('/').Last() ?? "";
        Assert.StartsWith("run:", operation, StringComparison.Ordinal);
        Guid runId = Guid.Parse(operation[4..]);

        string draftUrl = $"/v1/governance/runs/{runId:D}/pre-seal-finding-conflicts";
        JsonElement draft = await WaitForDraftAsync(reviewer, draftUrl, ct);
        await AssertUnsealedAsync();
        using HttpResponseMessage readiness = await reviewer.GetAsync($"/v1/governance/pre-finalize/readiness/{runId:N}", ct);
        string readinessBody = await readiness.Content.ReadAsStringAsync(ct);
        await AssertUnsealedAsync();
        using HttpResponseMessage finalize = await reviewer.PostAsync(
            IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(runId.ToString("N")), null, ct);
        string finalizeBody = await finalize.Content.ReadAsStringAsync(ct);
        await AssertUnsealedAsync();

        Assert.True(readiness.StatusCode == HttpStatusCode.OK, $"Readiness status {(int)readiness.StatusCode}: {readinessBody}");
        Assert.True(finalize.StatusCode == HttpStatusCode.Conflict, $"Finalize status {(int)finalize.StatusCode}: {finalizeBody}");
        using JsonDocument readinessJson = JsonDocument.Parse(readinessBody);
        using JsonDocument finalizeJson = JsonDocument.Parse(finalizeBody);
        JsonElement payload = readinessJson.RootElement;
        Assert.False(payload.GetProperty("readyToFinalize").GetBoolean());
        Assert.True(payload.GetProperty("finalizeQualityGateEnabled").GetBoolean());
        Assert.Equal(ProblemTypes.Conflict, finalizeJson.RootElement.GetProperty("type").GetString());
        string? detail = finalizeJson.RootElement.GetProperty("detail").GetString();
        bool hasScorecardBlock = payload.GetProperty("blocks").EnumerateArray().Any(block =>
            block.GetProperty("code").GetString() == "scorecard"
            && block.GetProperty("message").GetString() == scorecardReason);

        Assert.True(hasScorecardBlock && detail?.Contains(scorecardReason, StringComparison.Ordinal) == true,
            $"Expected the saved draft to be rejected by the scorecard in readiness and finalize. Readiness: {readinessBody} Finalize: {finalizeBody}");

        // Exact conflict approval is not an approval of the independent scorecard blocker.
        string conflictId = draft.GetProperty("conflictId").GetString()!;
        using HttpResponseMessage approval = await reviewer.PostAsJsonAsync($"{draftUrl}/{conflictId}/accept-primary",
            new { evidenceRevision = draft.GetProperty("evidenceRevision").GetString(), rationale = "Retain the reviewed primary." }, ct);
        Assert.Equal(HttpStatusCode.NoContent, approval.StatusCode);
        using HttpResponseMessage resume = await reviewer.PostAsync(IntegrationTestRunLifecycleSupport.ExecuteReviewRelativeUrl(runId), null, ct);
        string resumeBody = await resume.Content.ReadAsStringAsync(ct);
        Assert.True(resume.StatusCode == HttpStatusCode.Conflict && resumeBody.Contains(scorecardReason, StringComparison.Ordinal),
            $"Expected the production resume path to reject the independent scorecard blocker. Resume status {(int)resume.StatusCode}: {resumeBody}");
        await AssertUnsealedAsync();

        async Task AssertUnsealedAsync()
        {
            Assert.Equal(1, await CountAsync(host, runId, """
                SELECT COUNT(*) FROM dbo.Runs
                WHERE RunId=@run AND GoldenManifestId IS NULL AND FindingsSnapshotId IS NULL
                    AND DecisionTraceId IS NULL AND ArtifactBundleId IS NULL
                """, ct));
            Assert.Equal(1, await CountAsync(host, runId,
                "SELECT COUNT(*) FROM dbo.AuthorityFindingsReviewDrafts WHERE RunId=@run", ct));
            Assert.Equal(0, await CountAsync(host, runId,
                "SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Stage=N'seal_and_publish'", ct));
        }
    }

    [SkippableFact]
    public async Task Approved_run_reuses_original_sql_queue_input_and_seals_only_without_other_blockers()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable)) &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable)) &&
            !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(6));
        CancellationToken ct = budget.Token;
        await using ReviewFactory host = new();
        using HttpClient reviewer = await host.CreateBoundedClientAsync();
        reviewer.DefaultRequestHeaders.Authorization = new("Bearer", host.Token());
        using HttpClient application = host.CreateClient();
        application.DefaultRequestHeaders.Authorization = new("Bearer", host.Token(delegated: false));
        using HttpClient other = host.CreateClient();
        other.DefaultRequestHeaders.Authorization = new("Bearer", host.Token(project: Guid.NewGuid()));
        using HttpClient reader = host.CreateClient();
        reader.DefaultRequestHeaders.Authorization = new("Bearer", host.Token(role: ArchLucidRoles.Reader));

        Assert.Equal(1, await CountAsync(host, Guid.Empty,
            "SELECT COUNT(*) FROM sys.tables WHERE object_id=OBJECT_ID(N'dbo.AuthorityFindingsReviewDrafts')", ct));

        await ExerciseAsync(blocked: false);
        host.Fixture.IncludeUnrelatedFailure = true;
        await ExerciseAsync(blocked: true);

        async Task ExerciseAsync(bool blocked)
        {
            string scenario = blocked ? "SQL-PRESEAL-BLOCKED" : "SQL-PRESEAL-APPROVED";
            using HttpResponseMessage admit = await reviewer.PostAsJsonAsync("/v1/architecture/request/async",
                TestRequestFactory.CreateArchitectureRequest(TestRequestIds.ForScenario(scenario)), ct);
            Assert.True(admit.StatusCode == HttpStatusCode.Accepted, await admit.Content.ReadAsStringAsync(ct));
            string operation = admit.Headers.Location?.OriginalString.Split('/').Last() ?? "";
            Assert.StartsWith("run:", operation, StringComparison.Ordinal);
            Guid runId = Guid.Parse(operation[4..]);
            DateTime admittedUtc = await ScalarAsync<DateTime>(host, runId,
                "SELECT CreatedUtc FROM dbo.Runs WHERE RunId=@run", ct);
            string list = $"/v1/governance/runs/{runId:D}/pre-seal-finding-conflicts";
            string execute = IntegrationTestRunLifecycleSupport.ExecuteReviewRelativeUrl(runId);
            JsonElement review = await WaitForDraftAsync(reviewer, list, ct);
            string marker = review.GetProperty("conflictId").GetString()!;
            string revision = review.GetProperty("evidenceRevision").GetString()!;
            string accept = $"{list}/{marker}/accept-primary";
            Assert.False(review.GetProperty("accepted").GetBoolean());
            Assert.Equal(2, review.GetProperty("evidence").GetProperty("candidates").GetArrayLength());
            Assert.Equal(1, await CountAsync(host, runId,
                "SELECT COUNT(*) FROM dbo.AuthorityFindingsReviewDrafts WHERE RunId=@run", ct));
            Assert.Equal(0, await CountAsync(host, runId,
                "SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Stage=N'seal_and_publish'", ct));

            using HttpResponseMessage early = await reviewer.PostAsync(execute, null, ct);
            Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
            using HttpResponseMessage stale = await reviewer.PostAsJsonAsync(accept,
                new { evidenceRevision = new string('0', 64), rationale = "Stale fixture" }, ct);
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
            var valid = new { evidenceRevision = revision, rationale = "Fixture comparison supports retaining the primary." };
            using HttpResponseMessage nondelegated = await application.PostAsJsonAsync(accept, valid, ct);
            Assert.Equal(HttpStatusCode.Forbidden, nondelegated.StatusCode);
            using HttpResponseMessage missingRole = await reader.PostAsJsonAsync(accept, valid, ct);
            Assert.Equal(HttpStatusCode.Forbidden, missingRole.StatusCode);
            using HttpResponseMessage wrongProject = await other.PostAsJsonAsync(accept, valid, ct);
            Assert.Contains(wrongProject.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
            Assert.Equal(0, await CountReceiptsAsync(host, runId, ct));

            HttpResponseMessage[] approvals = await Task.WhenAll(Enumerable.Range(0, 4)
                .Select(_ => reviewer.PostAsJsonAsync(accept, valid, ct)));
            try
            {
                foreach (HttpResponseMessage response in approvals)
                    Assert.True(response.StatusCode == HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(ct));
            }
            finally
            {
                foreach (HttpResponseMessage response in approvals)
                    response.Dispose();
            }

            Assert.Equal(1, await CountReceiptsAsync(host, runId, ct));
            output.WriteLine("Concurrent delegated approvals produced one durable receipt.");
            using HttpResponseMessage resumed = await reviewer.PostAsync(execute, null, ct);
            string body = await resumed.Content.ReadAsStringAsync(ct);

            if (blocked)
            {
                Assert.False(resumed.IsSuccessStatusCode, body);
                Assert.DoesNotContain("Pinned inputs do not match", body, StringComparison.Ordinal);
                Assert.Equal(0, await CountAsync(host, runId,
                    "SELECT COUNT(*) FROM dbo.Runs WHERE RunId=@run AND (GoldenManifestId IS NOT NULL OR FindingsSnapshotId IS NOT NULL)", ct));
                Assert.Equal(0, await CountAsync(host, runId,
                    "SELECT COUNT(*) FROM dbo.FindingsSnapshots WHERE RunId=@run", ct));
                Assert.Equal(1, await CountAsync(host, runId, """
                    SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Stage=N'seal_and_publish' AND State=N'failed'
                    """, ct));
                output.WriteLine("The independent failure blocked sealing and rolled back the publication transaction.");
                return;
            }

            Assert.True(resumed.IsSuccessStatusCode, $"Resume status {(int)resumed.StatusCode}: {body}");
            Assert.Equal(1, await CountAsync(host, runId,
                "SELECT COUNT(*) FROM dbo.Runs WHERE RunId=@run AND GoldenManifestId IS NOT NULL AND FindingsSnapshotId IS NOT NULL", ct));
            Assert.Equal(1, await CountAsync(host, runId, """
                SELECT COUNT(*) FROM dbo.FindingSemanticSupportBandOverlays o
                JOIN dbo.Runs r ON o.FindingsSnapshotId=r.FindingsSnapshotId AND o.TenantId=r.TenantId
                    AND o.WorkspaceId=r.WorkspaceId AND o.ProjectId=r.ScopeProjectId
                WHERE r.RunId=@run AND o.FindingId=N'primary' AND o.FrozenAtUtc IS NOT NULL
                """, ct));
            Assert.Equal(1, await CountAsync(host, runId, """
                SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Stage=N'seal_and_publish'
                    AND State=N'succeeded' AND Attempts=1
                """, ct));
            Assert.Equal(admittedUtc, await ScalarAsync<DateTime>(host, runId,
                "SELECT CreatedUtc FROM dbo.Runs WHERE RunId=@run", ct));
            using HttpResponseMessage afterSeal = await reviewer.PostAsJsonAsync(accept, valid, ct);
            Assert.Equal(HttpStatusCode.NotFound, afterSeal.StatusCode);
            Assert.Equal(1, await CountReceiptsAsync(host, runId, ct));
            output.WriteLine("The same run sealed on its first publication attempt without resetting its admission time.");
        }
    }

    private static Task<int> CountReceiptsAsync(ReviewFactory host, Guid runId, CancellationToken ct) =>
        CountAsync(host, runId, "SELECT COUNT(*) FROM dbo.AuditEvents WHERE RunId=@run AND EventType=N'PreSealFindingConflictAccepted'", ct);

    private static Task<int> CountAsync(ReviewFactory host, Guid runId, string sql, CancellationToken ct) =>
        ScalarAsync<int>(host, runId, sql, ct);

    private static async Task<T> ScalarAsync<T>(ReviewFactory host, Guid runId, string sql, CancellationToken ct)
    {
        await using SqlConnection db = new(host.SqlConnectionString);
        await db.OpenAsync(ct);
        using SqlCommand command = new(sql, db);
        command.Parameters.AddWithValue("@run", runId);
        return (T)(await command.ExecuteScalarAsync(ct))!;
    }

    private static async Task<JsonElement> WaitForDraftAsync(HttpClient client, string url, CancellationToken ct)
    {
        for (int attempt = 0; attempt < 90; attempt++)
        {
            using HttpResponseMessage response = await client.GetAsync(url, ct);
            if (response.StatusCode == HttpStatusCode.OK)
            {
                JsonElement list = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
                if (list.GetArrayLength() != 0)
                    return list[0];
            }
            else
            {
                Assert.True(response.StatusCode == HttpStatusCode.NotFound, await response.Content.ReadAsStringAsync(ct));
            }

            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }

        throw new TimeoutException("The queued runner did not create a reviewable draft.");
    }

    private sealed class ReviewFactory : ArchLucidApiFactory
    {
        private const string Issuer = JwtLocalSigningWebAppFactory.JwtLocalTestIssuer;
        private const string Audience = JwtLocalSigningWebAppFactory.JwtLocalTestAudience;
        private readonly RSA _rsa = RSA.Create(2048);
        private readonly string _pem;

        public ConflictFixture Fixture { get; } = new();

        private readonly bool _enableScorecard;

        public ReviewFactory(bool enableScorecard = false) : base(sqlAuthorityStorage: true)
        {
            _enableScorecard = enableScorecard;
            _pem = Path.Combine(Path.GetTempPath(), $"archlucid-fnd067-{Guid.NewGuid():N}.pem");
            File.WriteAllText(_pem, _rsa.ExportSubjectPublicKeyInfoPem());
            JwtIntegrationTestEnvironmentOverrides.Apply(_pem, Issuer, Audience);
        }

        public string Token(bool delegated = true, Guid? project = null, string role = ArchLucidRoles.Admin)
        {
            List<Claim> claims =
            [
                new("sub", "fnd067-sql-reviewer"),
                new("oid", "3ef842ce-a4ce-4b1f-b93e-1a504334fca2"),
                new("name", "FND067 SQL fixture"),
                new("tenant_id", ScopeIds.DefaultTenant.ToString("D")),
                new("workspace_id", ScopeIds.DefaultWorkspace.ToString("D")),
                new("project_id", (project ?? ScopeIds.DefaultProject).ToString("D")),
                new("roles", role)
            ];
            if (delegated)
                claims.Add(new Claim("scp", "user_impersonation"));

            DateTime now = TimeProvider.System.GetUtcNow().UtcDateTime;
            JwtSecurityToken token = new(Issuer, Audience, claims, now.AddMinutes(-1), now.AddHours(1),
                new SigningCredentials(new RsaSecurityKey(_rsa), SecurityAlgorithms.RsaSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        protected override IReadOnlyDictionary<string, string?> GetAdditionalHostConfigurationOverrides()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["AnalysisExecution:EnableDurableAuthorityRecovery"] = "true",
                ["AnalysisExecution:EnablePreSealFindingConflictReview"] = "true",
                ["FeatureManagement:FeatureFlags:AsyncAuthorityPipeline"] = "true",
                ["FeatureManagement:AsyncAuthorityPipeline"] = "true",
                ["ArchLucidAuth:Mode"] = "JwtBearer",
                ["ArchLucidAuth:JwtSigningPublicKeyPemPath"] = _pem,
                ["ArchLucidAuth:JwtLocalIssuer"] = Issuer,
                ["ArchLucidAuth:JwtLocalAudience"] = Audience,
                ["Authentication:ApiKey:DevelopmentBypassAll"] = "false",
            };

            if (_enableScorecard)
                overrides[$"{FinalizeQualityGateOptions.SectionPath}:Enabled"] = "true";

            return overrides;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
                });
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    options.ConfigurationManager = null;
                    options.Authority = string.Empty;
                    options.MetadataAddress = string.Empty;
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true, ValidIssuer = Issuer,
                        ValidateAudience = true, ValidAudience = Audience,
                        ValidateIssuerSigningKey = true, IssuerSigningKey = new RsaSecurityKey(_rsa.ExportParameters(false)),
                        ValidateLifetime = true, RoleClaimType = "roles", NameClaimType = "name"
                    };
                });
                services.RemoveAll<IFindingsOrchestrator>();
                services.AddSingleton<IFindingsOrchestrator>(Fixture);
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _rsa.Dispose();
                JwtIntegrationTestEnvironmentOverrides.Clear();
                File.Delete(_pem);
            }
        }
    }

    private sealed class ConflictFixture : IFindingsOrchestrator
    {
        public volatile bool IncludeUnrelatedFailure;
        public volatile bool IncludeBlockingScorecardFinding;

        public Task<FindingsSnapshot> GenerateFindingsSnapshotAsync(Guid runId, Guid contextSnapshotId,
            GraphSnapshot graphSnapshot, CancellationToken ct, FindingAnalysisContext? analysisContext = null)
        {
            var snapshot = new FindingsSnapshot
            {
                RunId = runId, FindingsSnapshotId = Guid.NewGuid(), ContextSnapshotId = contextSnapshotId,
                GraphSnapshotId = graphSnapshot.GraphSnapshotId, CreatedUtc = TimeProvider.System.GetUtcNow().UtcDateTime,
                GenerationStatus = FindingsSnapshotGenerationStatus.PartiallyComplete,
                Findings = [CreateFinding("primary", "engine-a", "Retain the fixture rule")],
            };
            FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot,
                [CreateFinding("alternate", "engine-b", "Change the fixture rule")], TimeProvider.System);
            if (IncludeBlockingScorecardFinding)
            {
                Finding blocking = CreateFinding("scorecard-critical", "engine-c", "Resolve the independent critical fixture finding");
                blocking.PolicyRuleId = "scorecard-critical-rule";
                blocking.Severity = FindingSeverity.Critical;
                snapshot.Findings.Add(blocking);
            }

            if (IncludeUnrelatedFailure)
                snapshot.EngineFailures.Add(new FindingEngineFailure
                {
                    Category = "Security", EngineType = "unavailable-engine", ExceptionType = "Unavailable",
                    ErrorMessage = "Independent fixture engine failure.",
                });

            return Task.FromResult(snapshot);
        }

        private static Finding CreateFinding(string id, string engine, string recommendation) => new()
        {
            FindingId = id, FindingType = "Control", EngineType = engine, Category = "Security", PolicyRuleId = "fixture-rule",
            Title = "Review test exposure", Rationale = "Fixture inputs differ.",
            Severity = FindingSeverity.Warning, RecommendedActions = [recommendation], EvidenceRefs = [$"fixture:{id}"],
        };
    }
}
