using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Models;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Application.Runs.Orchestration.Pipeline.Stages;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Requests;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;
using ArchLucid.Host.Core.Hosted;
using ArchLucid.Persistence.Orchestration;
using ArchLucid.Persistence.Serialization;
using ArchLucid.TestSupport;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

using Xunit.Abstractions;

using IFindingsOrchestrator = ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
[Collection("ArchLucidEnvMutation")]
public sealed class PreSealFindingConflictSqlIntegrationTests(ITestOutputHelper output)
{
    // Hosted disposable-SQL evidence for FND-076 restart parity (#9461 outbox/bundle ordering on master).
    [SkippableFact]
    public async Task Same_pins_reuse_sql_checkpoints_and_publish_like_clean_after_interruption()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable)) &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable)) &&
            !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(4));
        CancellationToken ct = budget.Token;
        await using ReviewFactory host = new(recoveryParity: true);
        host.PinGate.Release.TrySetResult(true);
        using HttpClient reviewer = await host.CreateBoundedClientAsync();
        reviewer.DefaultRequestHeaders.Authorization = new("Bearer", host.Token());

        Guid clean = await AdmitAsync("FND076-CLEAN");
        await WaitForSealAsync(clean, "restart-clean");
        string originalHash = await ManifestHashAsync(clean);
        byte[] cleanFindings = await FindingProjectionAsync(clean);

        host.ArtifactGate.Arm();
        Guid resumed = await AdmitAsync("FND076-RESUME");
        Assert.Equal(resumed, await host.ArtifactGate.Entered.Task.WaitAsync(ct));
        var original = host.Services.GetServices<IHostedService>().OfType<AuthorityPipelineWorkHostedService>().Single();
        using (var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
            await original.StopAsync(stop.Token);

        // Read committed upstream identities after the interrupted publication transaction rolls back.
        string checkpoints = await UpstreamIdentityAsync(resumed);
        string pins = await PinIdentityAsync(resumed);
        Assert.Equal(0, await CountAsync(host, resumed, "SELECT COUNT(*) FROM dbo.GoldenManifests WHERE RunId=@run", ct));
        Assert.Equal(1, await CountAsync(host, resumed, """
            SELECT COUNT(*) FROM dbo.AnalysisStageRecovery
            WHERE RunId=@run AND Stage=N'seal_and_publish' AND Attempts=1 AND State=N'retry'
            """, ct));
        await UpdateFixtureAsync(host, resumed, """
            UPDATE dbo.AuthorityPipelineWorkOutbox SET LockedUntilUtc=DATEADD(second,-1,SYSUTCDATETIME())
            WHERE RunId=@run AND ProcessedUtc IS NULL AND DeadLetteredUtc IS NULL
            """, ct);

        using var replacement = ActivatorUtilities.CreateInstance<AuthorityPipelineWorkHostedService>(host.Services);
        try
        {
            await replacement.StartAsync(ct);
            await WaitForSealAsync(resumed, "restart-resumed");
            Assert.Equal(pins, await PinIdentityAsync(resumed));
            Assert.Equal(pins, await PinIdentityAsync(clean));
            Assert.Equal(checkpoints, await UpstreamIdentityAsync(resumed));
            Assert.Equal(cleanFindings, await FindingProjectionAsync(resumed));
            Assert.Equal(originalHash, await ManifestHashAsync(clean));
            Assert.False(string.IsNullOrWhiteSpace(await ManifestHashAsync(resumed)));
            Assert.Equal(await RuleSetHashAsync(clean), await RuleSetHashAsync(resumed));
            Assert.Equal(1, await CountAsync(host, resumed, """
                SELECT COUNT(*) FROM dbo.AnalysisStageRecovery
                WHERE RunId=@run AND Stage=N'seal_and_publish' AND State=N'succeeded' AND Attempts=2
                """, ct));
            output.WriteLine("Unchanged policy and evidence pins reused three SQL checkpoints. Publication succeeded once after interruption.");
        }
        finally
        {
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await replacement.StopAsync(stop.Token);
        }

        async Task<Guid> AdmitAsync(string name)
        {
            using HttpResponseMessage response = await reviewer.PostAsJsonAsync("/v1/architecture/request/async",
                TestRequestFactory.CreateArchitectureRequest(TestRequestIds.ForScenario(name)), ct);
            Assert.True(response.StatusCode == HttpStatusCode.Accepted, await response.Content.ReadAsStringAsync(ct));
            string operation = response.Headers.Location?.OriginalString.Split('/').Last() ?? "";
            Assert.StartsWith("run:", operation, StringComparison.Ordinal);
            return Guid.Parse(operation[4..]);
        }

        async Task WaitForSealAsync(Guid id, string phase)
        {
            FocusedBoundaryTestEvidence.Stage(output, $"{phase}-outbox-terminal");
            await WaitForPublicationOutboxAsync(host, id, phase, ct);
            FocusedBoundaryTestEvidence.Stage(output, $"{phase}-manifest-row");
            Assert.Equal(1, await CountAsync(host, id, "SELECT COUNT(*) FROM dbo.GoldenManifests WHERE RunId=@run", ct));
            FocusedBoundaryTestEvidence.Stage(output, $"{phase}-finalize-readback");
            using HttpResponseMessage finalize = await reviewer.PostAsync(
                IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(id.ToString("N")), null, ct);
            CommitRunResponse result = await finalize.ReadJsonForTestAsync<CommitRunResponse>(
                IntegrationTestBase.CreateApiJsonOptions(), ct);
            Assert.Equal(id, Guid.Parse(result.Manifest.RunId));
            Assert.Contains(result.CommittedArtifactInventory, item => item.ArtifactName == "decision-trace");
            Assert.Contains(result.CommittedArtifactInventory, item => item.ArtifactName == "findings-snapshot");
        }

        Task<string> ManifestHashAsync(Guid id) => ScalarAsync<string>(host, id,
            "SELECT ManifestHash FROM dbo.GoldenManifests WHERE RunId=@run", ct);

        Task<string> RuleSetHashAsync(Guid id) => ScalarAsync<string>(host, id,
            "SELECT RuleSetHash FROM dbo.GoldenManifests WHERE RunId=@run", ct);

        async Task<string> PinIdentityAsync(Guid id)
        {
            string value = await ScalarAsync<string>(host, id, """
                SELECT CONVERT(varchar(64), PinnedPolicyPackIdsHashSha256, 2) + ':' +
                       CONVERT(varchar(64), PinnedEvidencePackagePinsHashSha256, 2)
                FROM dbo.Runs WHERE RunId=@run
                """, ct);
            Assert.Matches("^[A-F0-9]{64}:[A-F0-9]{64}$", value);
            return value;
        }

        async Task<string> UpstreamIdentityAsync(Guid id)
        {
            const string selected = """
                FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Pipeline=N'authority'
                  AND Stage IN (N'context_ingestion', N'graph', N'findings') AND State=N'succeeded'
                """;
            Assert.Equal(3, await CountAsync(host, id, "SELECT COUNT(*) " + selected, ct));
            return await ScalarAsync<string>(host, id, """
                SELECT STRING_AGG(CONCAT(Stage,N':',InputVersion,N':',ResultReference,N':',Fence,N':',Attempts),N'|')
                    WITHIN GROUP (ORDER BY Stage)
                """ + " " + selected, ct);
        }

        async Task<byte[]> FindingProjectionAsync(Guid id)
        {
            string json = await ScalarAsync<string>(host, id, """
                SELECT s.FindingsJson FROM dbo.FindingsSnapshots AS s
                JOIN dbo.Runs AS r ON r.FindingsSnapshotId=s.FindingsSnapshotId AND r.RunId=s.RunId
                WHERE r.RunId=@run
                """, ct);
            var snapshot = JsonEntitySerializer.Deserialize<FindingsSnapshot>(json);
            Assert.Equal(FindingsSnapshotGenerationStatus.Complete, snapshot.GenerationStatus);
            Finding control = Assert.Single(snapshot.Findings, finding => finding.FindingId == "primary");
            Assert.Equal(new[] { "Retain the fixture rule" }, control.RecommendedActions);
            return JsonSerializer.SerializeToUtf8Bytes(snapshot.Findings.Select(finding => JsonSerializer.Serialize(new
            {
                finding.FindingType, finding.EngineType, finding.PolicyRuleId, finding.Severity,
                finding.EnforcementTier, finding.Classification, finding.RecommendedActions,
            })).Order(StringComparer.Ordinal));
        }
    }

    [SkippableFact]
    public async Task Reviewable_partial_findings_do_not_unlock_word_export()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable)) &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable)) &&
            !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(90));
        CancellationToken ct = budget.Token;
        await using ReviewFactory host = new();
        using HttpClient reviewer = await host.CreateBoundedClientAsync();
        reviewer.DefaultRequestHeaders.Authorization = new("Bearer", host.Token());

        host.PinGate.Release.TrySetResult(true);
        using HttpResponseMessage admitted = await reviewer.PostAsJsonAsync("/v1/architecture/request/async",
            TestRequestFactory.CreateArchitectureRequest(TestRequestIds.ForScenario("FND067-PARTIAL-WORD")), ct);
        Assert.Equal(HttpStatusCode.Accepted, admitted.StatusCode);
        string operation = admitted.Headers.Location?.OriginalString.Split('/').Last() ?? "";
        Assert.StartsWith("run:", operation, StringComparison.Ordinal);
        Guid runId = Guid.Parse(operation[4..]);

        JsonElement draft = await WaitForDraftAsync(reviewer,
            $"/v1/governance/runs/{runId:D}/pre-seal-finding-conflicts", ct);
        Assert.False(draft.GetProperty("accepted").GetBoolean());
        Assert.Equal(2, draft.GetProperty("evidence").GetProperty("candidates").GetArrayLength());

        using HttpResponseMessage readiness = await reviewer.GetAsync($"/v1/governance/pre-finalize/readiness/{runId:D}", ct);
        await readiness.EnsureSuccessForTestAsync();
        using JsonDocument ready = JsonDocument.Parse(await readiness.Content.ReadAsStringAsync(ct));
        Assert.False(ready.RootElement.GetProperty("readyToFinalize").GetBoolean());
        Assert.Equal("authority_preseal_review_pending",
            Assert.Single(ready.RootElement.GetProperty("blocks").EnumerateArray()).GetProperty("code").GetString());

        using HttpResponseMessage download = await reviewer.GetAsync($"/v1/runs/{runId:D}/export/docx", ct);
        Assert.Equal(HttpStatusCode.Conflict, download.StatusCode);
        using JsonDocument problem = JsonDocument.Parse(await download.Content.ReadAsStringAsync(ct));
        Assert.Contains("Export requires a finalized review", problem.RootElement.GetProperty("detail").GetString());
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

        using var replacementWorker = ActivatorUtilities.CreateInstance<AuthorityPipelineWorkHostedService>(host.Services);
        try
        {
            await ExerciseAsync(blocked: false, expired: false, oldBuild: false);
            host.Fixture.IncludeUnrelatedFailure = true;
            await ExerciseAsync(blocked: true, expired: false, oldBuild: false);
            host.Fixture.IncludeUnrelatedFailure = false;
            await ExerciseAsync(blocked: false, expired: true, oldBuild: false);
            await ExerciseAsync(blocked: false, expired: false, oldBuild: true);
        }
        finally
        {
            using CancellationTokenSource stop = new(TimeSpan.FromSeconds(15));
            await replacementWorker.StopAsync(stop.Token);
        }

        async Task ExerciseAsync(bool blocked, bool expired, bool oldBuild)
        {
            bool verifyRedelivery = !blocked && !expired && !oldBuild;
            string scenario = blocked ? "SQL-PRESEAL-BLOCKED" : expired ? "SQL-PRESEAL-EXPIRED"
                : oldBuild ? "SQL-PRESEAL-OLD-BUILD" : "SQL-PRESEAL-APPROVED";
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
            int? admissionRetries = verifyRedelivery ? await AssertWorkerWaitsForVersionPinAsync(host, runId, ct) : null;

            JsonElement review = await WaitForDraftAsync(reviewer, list, ct);
            string marker = review.GetProperty("conflictId").GetString()!;
            string revision = review.GetProperty("evidenceRevision").GetString()!;
            string accept = $"{list}/{marker}/accept-primary";
            Assert.False(review.GetProperty("accepted").GetBoolean());
            JsonElement candidates = review.GetProperty("evidence").GetProperty("candidates");
            Assert.Equal(2, candidates.GetArrayLength());
            Assert.All(candidates.EnumerateArray(), candidate =>
                Assert.Equal("Control", candidate.GetProperty("sourceContext").GetProperty("findingType").GetString()));
            Assert.Contains(review.GetProperty("differences").EnumerateArray(), difference =>
                string.Equals("Remediation", difference.GetString(), StringComparison.OrdinalIgnoreCase));
            Assert.Equal(1, await CountAsync(host, runId,
                "SELECT COUNT(*) FROM dbo.AuthorityFindingsReviewDrafts WHERE RunId=@run", ct));
            Assert.Equal(0, await CountAsync(host, runId,
                "SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Stage=N'seal_and_publish'", ct));

            if (verifyRedelivery)
            {
                await RestartAtAckBoundaryAsync(host, replacementWorker, runId, ct);
                using HttpResponseMessage readiness = await reviewer.GetAsync($"/v1/governance/pre-finalize/readiness/{runId:D}", ct);
                string readinessBody = await readiness.Content.ReadAsStringAsync(ct);
                Assert.True(readiness.IsSuccessStatusCode, readinessBody);
                using JsonDocument pausedReadiness = JsonDocument.Parse(readinessBody);
                JsonElement paused = pausedReadiness.RootElement;
                Assert.False(paused.GetProperty("readyToFinalize").GetBoolean());
                Assert.False(paused.GetProperty("checklist").GetProperty("readyToFinalize").GetBoolean());
                Assert.Equal("authority_preseal_review_pending",
                    Assert.Single(paused.GetProperty("blocks").EnumerateArray()).GetProperty("code").GetString());
                Assert.Contains("Awaiting review", readinessBody, StringComparison.Ordinal);
                Assert.DoesNotContain("Change the fixture rule", readinessBody, StringComparison.Ordinal);
                using HttpResponseMessage checklist = await reviewer.GetAsync($"/v1/governance/pre-finalize/checklist/{runId:D}", ct);
                Assert.Equal(HttpStatusCode.Conflict, checklist.StatusCode);
                using HttpResponseMessage otherRead = await other.GetAsync($"/v1/governance/pre-finalize/readiness/{runId:D}", ct);
                Assert.Equal(HttpStatusCode.NotFound, otherRead.StatusCode);
                Assert.DoesNotContain("authority_preseal_review_pending",
                    await otherRead.Content.ReadAsStringAsync(ct), StringComparison.Ordinal);
            }

            await WaitForWorkerPauseAsync(host, runId, ct);
            int attempts = await ScalarAsync<int>(host, runId,
                "SELECT AttemptCount FROM dbo.AuthorityPipelineWorkOutbox WHERE RunId=@run", ct);

            if (admissionRetries.HasValue)
                Assert.Equal(admissionRetries.Value, attempts);
            string pendingStatus = await ReadStatusAsync(host, runId, ct);
            Assert.NotEqual("Failed", pendingStatus);
            await AssertUnpublishedPauseAsync(host, runId, attempts, ct);

            using HttpResponseMessage early = await reviewer.PostAsync(execute, null, ct);
            Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
            Assert.Equal(pendingStatus, await ReadStatusAsync(host, runId, ct));

            if (verifyRedelivery)
            {
                await RedeliverWithFreshWorkerAsync(host, runId, ct);
                await AssertUnpublishedPauseAsync(host, runId, attempts, ct);
                Assert.Equal(pendingStatus, await ReadStatusAsync(host, runId, ct));
            }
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
            await AssertUnpublishedPauseAsync(host, runId, attempts, ct);

            if (verifyRedelivery)
            {
                await RedeliverWithFreshWorkerAsync(host, runId, ct);
                await AssertUnpublishedPauseAsync(host, runId, attempts, ct);
                Assert.Equal(pendingStatus, await ReadStatusAsync(host, runId, ct));
                output.WriteLine("Fresh worker redelivery before and after approval did not spend a retry, duplicate the draft, or publish.");
            }

            if (expired)
                await MoveAdmissionBeyondDeadlineAsync(host, runId, ct);

            if (oldBuild)
            {
                await SetPriorBuildFingerprintAsync(host, runId, ct);
                using HttpResponseMessage rejected = await reviewer.PostAsync(execute, null, ct);
                Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
                Assert.Contains("Pinned inputs do not match", await rejected.Content.ReadAsStringAsync(ct), StringComparison.Ordinal);
                Assert.Equal(1, await CountAsync(host, runId,
                    "SELECT COUNT(*) FROM dbo.AuthorityFindingsReviewDrafts WHERE RunId=@run", ct));
                Assert.Equal(0, await CountAsync(host, runId,
                    "SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Stage=N'seal_and_publish'", ct));
                output.WriteLine("An incompatible build fingerprint blocked resume without rewriting or publishing the retained draft.");
                return;
            }

            string body;
            HttpStatusCode resumeStatus;

            if (verifyRedelivery)
            {
                HttpResponseMessage[] concurrent = await Task.WhenAll(
                    reviewer.PostAsync(execute, null, ct), reviewer.PostAsync(execute, null, ct));
                try
                {
                    body = string.Join(Environment.NewLine, await Task.WhenAll(
                        concurrent.Select(response => response.Content.ReadAsStringAsync(ct))));
                    Assert.True(concurrent.Any(response => response.IsSuccessStatusCode), body);
                    resumeStatus = HttpStatusCode.OK;
                }
                finally
                {
                    foreach (HttpResponseMessage response in concurrent)
                        response.Dispose();
                }
            }
            else
            {
                using HttpResponseMessage resumed = await reviewer.PostAsync(execute, null, ct);
                resumeStatus = resumed.StatusCode;
                body = await resumed.Content.ReadAsStringAsync(ct);
            }

            if (expired)
            {
                Assert.Equal(HttpStatusCode.BadRequest, resumeStatus);
                Assert.Contains("authority.queue", body, StringComparison.Ordinal);
                Assert.Equal(0, await CountAsync(host, runId,
                    "SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Stage=N'seal_and_publish'", ct));
                Assert.Equal(0, await CountAsync(host, runId,
                    "SELECT COUNT(*) FROM dbo.Runs WHERE RunId=@run AND (GoldenManifestId IS NOT NULL OR FindingsSnapshotId IS NOT NULL)", ct));
                output.WriteLine("Explicit execute after the original admission deadline did not claim publication.");
                return;
            }

            if (blocked)
            {
                Assert.False((int)resumeStatus is >= 200 and < 300, body);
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

            Assert.True((int)resumeStatus is >= 200 and < 300, $"Resume status {(int)resumeStatus}: {body}");
            Assert.Equal(1, await CountAsync(host, runId, "SELECT COUNT(*) FROM dbo.FindingsSnapshots WHERE RunId=@run", ct));
            Assert.Equal(1, await CountAsync(host, runId, "SELECT COUNT(*) FROM dbo.GoldenManifests WHERE RunId=@run", ct));
            Assert.NotEqual("Failed", await ReadStatusAsync(host, runId, ct));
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
            string persistedFindings = await ScalarAsync<string>(host, runId, """
                SELECT s.FindingsJson FROM dbo.FindingsSnapshots AS s
                JOIN dbo.Runs AS r ON r.FindingsSnapshotId = s.FindingsSnapshotId AND r.RunId = s.RunId
                WHERE r.RunId = @run
                """, ct);
            Assert.DoesNotContain(FindingMergeReviewEvidence.PropertyKey, persistedFindings, StringComparison.Ordinal);
            Assert.Equal(0, await CountAsync(host, runId, """
                SELECT COUNT(*) FROM dbo.FindingProperties AS p
                JOIN dbo.FindingRecords AS f ON p.FindingRecordId = f.FindingRecordId
                JOIN dbo.Runs AS r ON f.FindingsSnapshotId = r.FindingsSnapshotId
                WHERE r.RunId = @run AND p.PropertyKey = N'findingMerge.reviewEvidence.v1'
                """, ct));
            string publishedReceipt = await ScalarAsync<string>(host, runId, """
                SELECT p.PropertyValue FROM dbo.FindingProperties AS p
                JOIN dbo.FindingRecords AS f ON p.FindingRecordId = f.FindingRecordId
                JOIN dbo.Runs AS r ON f.FindingsSnapshotId = r.FindingsSnapshotId
                WHERE r.RunId = @run AND p.PropertyKey = N'findingMerge.preSealReceipt.v1'
                """, ct);
            Assert.Equal(revision, publishedReceipt);
            Assert.Contains(AuthorityAnalysisCoverage.MergeConflictResolutionActionProperty, persistedFindings,
                StringComparison.Ordinal);
            Assert.DoesNotContain("Change the fixture rule", persistedFindings, StringComparison.Ordinal);
            Assert.Equal(admittedUtc, await ScalarAsync<DateTime>(host, runId,
                "SELECT CreatedUtc FROM dbo.Runs WHERE RunId=@run", ct));
            using HttpResponseMessage afterSeal = await reviewer.PostAsJsonAsync(accept, valid, ct);
            Assert.Equal(HttpStatusCode.NotFound, afterSeal.StatusCode);
            Assert.Equal(1, await CountReceiptsAsync(host, runId, ct));
            output.WriteLine("The same run sealed on its first publication attempt without resetting its admission time.");
        }
    }

    private async Task<int> AssertWorkerWaitsForVersionPinAsync(ReviewFactory host, Guid runId, CancellationToken ct)
    {
        try
        {
            using CancellationTokenSource observation = CancellationTokenSource.CreateLinkedTokenSource(ct);
            observation.CancelAfter(TimeSpan.FromSeconds(60));
            CancellationToken observed = observation.Token;
            Assert.Equal(runId, await host.PinGate.Entered.Task.WaitAsync(observed));

            int state;
            do
            {
                state = await ScalarAsync<int>(host, runId, """
                    SELECT CASE
                        WHEN EXISTS (SELECT 1 FROM dbo.AnalysisStageRecovery
                                     WHERE RunId = @run AND Stage = N'context_ingestion') THEN 2
                        WHEN EXISTS (SELECT 1 FROM dbo.AuthorityPipelineWorkOutbox
                                     WHERE RunId = @run AND LastAttemptError LIKE N'%waiting for its admission evidence pins%') THEN 1
                        ELSE 0
                    END
                    """, observed);

                if (state == 0)
                    await Task.Delay(TimeSpan.FromMilliseconds(200), observed);
            } while (state == 0);

            Assert.True(state == 1, "Worker claimed context_ingestion before the admission version pin was committed.");
            Assert.Equal(1, await CountAsync(host, runId, """
                SELECT COUNT(*) FROM dbo.Runs
                WHERE RunId = @run AND KnowledgeModelId IS NOT NULL AND ArchitectureVersionId IS NULL
                """, observed));
        }
        finally
        {
            host.PinGate.Release.TrySetResult(true);
        }

        output.WriteLine("The worker deferred before claiming context ingestion while the real admission version pin was held.");
        return await ScalarAsync<int>(host, runId, "SELECT AttemptCount FROM dbo.AuthorityPipelineWorkOutbox WHERE RunId=@run", ct);
    }

    private async Task WaitForPublicationOutboxAsync(ReviewFactory host, Guid runId, string phase, CancellationToken ct)
    {
        using var observation = CancellationTokenSource.CreateLinkedTokenSource(ct);
        observation.CancelAfter(TimeSpan.FromSeconds(45));
        CancellationToken observed = observation.Token;
        string state = "not-read";
        try
        {
            await using SqlConnection db = new(host.SqlConnectionString);
            await db.OpenAsync(observed);
            using SqlCommand command = db.CreateCommand();
            command.CommandText = """
                SELECT CASE
                    WHEN o.OutboxId IS NULL THEN N'missing-delivery'
                    WHEN o.DeadLetteredUtc IS NOT NULL THEN N'dead-lettered'
                    WHEN o.ProcessedUtc IS NOT NULL THEN N'processed'
                    WHEN o.LastAttemptError LIKE N'%waiting for its admission evidence pins%' THEN N'waiting-admission-pins'
                    WHEN o.LastAttemptError LIKE N'%evidence bundle is not bound to this run%' THEN N'waiting-evidence-bundle'
                    WHEN o.LastAttemptError IS NOT NULL THEN N'retry-error-recorded'
                    WHEN o.LockedUntilUtc > SYSUTCDATETIME() THEN N'leased'
                    WHEN o.AttemptCount = 0 THEN N'not-claimed'
                    ELSE N'pending'
                END
                FROM (VALUES (1)) AS singleton(n)
                LEFT JOIN dbo.AuthorityPipelineWorkOutbox AS o
                  ON o.RunId=@run AND o.TenantId=@tenant AND o.WorkspaceId=@workspace AND o.ProjectId=@project
                """;
            command.Parameters.AddWithValue("@run", runId);
            command.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
            command.Parameters.AddWithValue("@workspace", ScopeIds.DefaultWorkspace);
            command.Parameters.AddWithValue("@project", ScopeIds.DefaultProject);

            do
            {
                state = Assert.IsType<string>(await command.ExecuteScalarAsync(observed));
                if (state is "processed" or "dead-lettered")
                    break;
                await Task.Delay(TimeSpan.FromMilliseconds(200), observed);
            } while (true);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            FocusedBoundaryTestEvidence.Stage(output, $"{phase}-outbox-{state}");
            throw;
        }
        catch (SqlException)
        {
            FocusedBoundaryTestEvidence.Stage(output, $"{phase}-outbox-query-error");
            throw;
        }

        FocusedBoundaryTestEvidence.Stage(output, $"{phase}-outbox-{state}");
        Assert.Equal("processed", state);
    }

    private static async Task WaitForWorkerPauseAsync(ReviewFactory host, Guid runId, CancellationToken ct)
    {
        using CancellationTokenSource observation = CancellationTokenSource.CreateLinkedTokenSource(ct);
        observation.CancelAfter(TimeSpan.FromSeconds(45));
        CancellationToken observed = observation.Token;
        int disposition;
        do
        {
            disposition = await ScalarAsync<int>(host, runId, """
                SELECT CASE
                    WHEN o.DeadLetteredUtc IS NOT NULL AND r.LegacyRunStatus = N'Failed' THEN 2
                    WHEN o.ProcessedUtc IS NOT NULL AND o.DeadLetteredUtc IS NULL THEN 1
                    ELSE 0 END
                FROM dbo.AuthorityPipelineWorkOutbox AS o JOIN dbo.Runs AS r ON o.RunId = r.RunId
                WHERE o.RunId = @run
                """, observed);

            if (disposition == 0)
                await Task.Delay(TimeSpan.FromMilliseconds(200), observed);
        } while (disposition == 0);

        Assert.True(disposition == 1, "Worker dead-lettered the reviewable draft and marked the run failed.");
    }

    private static async Task RestartAtAckBoundaryAsync(
        ReviewFactory host, AuthorityPipelineWorkHostedService replacement, Guid runId, CancellationToken ct)
    {
        using var observation = CancellationTokenSource.CreateLinkedTokenSource(ct);
        observation.CancelAfter(TimeSpan.FromSeconds(42));
        Guid outboxId = await host.AckGate.Entered.Task.WaitAsync(observation.Token);
        Assert.Equal(outboxId, await ScalarAsync<Guid>(host, runId, """
            SELECT OutboxId FROM dbo.AuthorityPipelineWorkOutbox WHERE RunId=@run AND ProcessedUtc IS NULL
            """, ct));
        Assert.Equal(1, await CountAsync(host, runId,
            "SELECT COUNT(*) FROM dbo.AuthorityFindingsReviewDrafts WHERE RunId=@run", ct));
        var original = host.Services.GetServices<IHostedService>().OfType<AuthorityPipelineWorkHostedService>().Single();
        await original.StopAsync(observation.Token);
        // Advance only the abandoned delivery lease in the fixture; the real worker still performs claim and replay.
        await UpdateFixtureAsync(host, runId, """
            UPDATE dbo.AuthorityPipelineWorkOutbox SET LockedUntilUtc = DATEADD(second, -1, SYSUTCDATETIME())
            WHERE RunId=@run AND ProcessedUtc IS NULL AND DeadLetteredUtc IS NULL
            """, ct);
        await replacement.StartAsync(ct);
    }

    private static Task SetPriorBuildFingerprintAsync(ReviewFactory host, Guid runId, CancellationToken ct) =>
        UpdateFixtureAsync(host, runId, """
            UPDATE dbo.AnalysisStageRecovery SET InputVersion = REPLICATE(N'0', 64)
            WHERE RunId=@run AND Pipeline=N'authority' AND Stage=N'context_ingestion' AND State=N'succeeded'
            """, ct);

    private static async Task UpdateFixtureAsync(ReviewFactory host, Guid runId, string sql, CancellationToken ct)
    {
        await using SqlConnection db = new(host.SqlConnectionString);
        await db.OpenAsync(ct);
        using SqlCommand command = new(sql, db);
        command.Parameters.AddWithValue("@run", runId);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
    }

    private static Task<string> ReadStatusAsync(ReviewFactory host, Guid runId, CancellationToken ct) =>
        ScalarAsync<string>(host, runId, "SELECT ISNULL(LegacyRunStatus, N'') FROM dbo.Runs WHERE RunId=@run", ct);

    private static async Task AssertUnpublishedPauseAsync(ReviewFactory host, Guid runId, int expectedAttempts, CancellationToken ct)
    {
        Assert.Equal(expectedAttempts, await ScalarAsync<int>(host, runId, """
            SELECT AttemptCount FROM dbo.AuthorityPipelineWorkOutbox
            WHERE RunId=@run AND ProcessedUtc IS NOT NULL AND DeadLetteredUtc IS NULL
            """, ct));
        Assert.Equal(1, await CountAsync(host, runId,
            "SELECT COUNT(*) FROM dbo.AuthorityFindingsReviewDrafts WHERE RunId=@run", ct));
        Assert.Equal(1, await CountAsync(host, runId, """
            SELECT COUNT(*) FROM dbo.Runs WHERE RunId=@run AND GoldenManifestId IS NULL AND FindingsSnapshotId IS NULL
                AND CompletedUtc IS NULL
            """, ct));
        Assert.Equal(0, await CountAsync(host, runId,
            "SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE RunId=@run AND Stage IN (N'seal_and_publish', N'agent_handoff')", ct));
    }

    private static async Task MoveAdmissionBeyondDeadlineAsync(ReviewFactory host, Guid runId, CancellationToken ct)
    {
        // Only the disposable fixture clock is aged. Production uses the original persisted admission.
        await using SqlConnection db = new(host.SqlConnectionString);
        await db.OpenAsync(ct);
        using SqlCommand command = new("""
            UPDATE dbo.Runs SET CreatedUtc = DATEADD(day, -2, CreatedUtc)
            WHERE RunId = @run AND GoldenManifestId IS NULL AND FindingsSnapshotId IS NULL
            """, db);
        command.Parameters.AddWithValue("@run", runId);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
    }

    private static async Task RedeliverWithFreshWorkerAsync(ReviewFactory host, Guid runId, CancellationToken ct)
    {
        const string outbox = " FROM dbo.AuthorityPipelineWorkOutbox WHERE RunId=@run";
        AuthorityPipelineWorkOutboxEntry delivery = new()
        {
            OutboxId = await ScalarAsync<Guid>(host, runId, "SELECT OutboxId" + outbox, ct),
            RunId = runId,
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
            PayloadJson = await ScalarAsync<string>(host, runId, "SELECT PayloadJson" + outbox, ct),
        };
        var worker = ActivatorUtilities.CreateInstance<AuthorityPipelineExecuteWorkHandler>(host.Services);
        AuthorityPipelineWorkPayload payload = AuthorityPipelineWorkPayloadJson.Deserialize(delivery.PayloadJson)
            ?? throw new InvalidOperationException("The paused outbox did not retain its execute input.");
        await worker.HandleAsync(delivery, payload, ct);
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
                string body = await response.Content.ReadAsStringAsync(ct); JsonElement list = JsonSerializer.Deserialize<JsonElement>(body)!;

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
        private readonly bool _recoveryParity;

        public ConflictFixture Fixture { get; } = new();
        public WorkerAckGate AckGate { get; } = new();
        public AdmissionVersionPinGate PinGate { get; } = new();
        public PublicationArtifactGate ArtifactGate { get; } = new();

        public ReviewFactory(bool recoveryParity = false) : base(sqlAuthorityStorage: true)
        {
            _recoveryParity = recoveryParity;
            Fixture.IncludeConflict = !recoveryParity;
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
            var settings = new Dictionary<string, string?>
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

            if (_recoveryParity)
                settings["AnalysisExecution:EnableDependencyAwareAnalysisReuse"] = "true";
            return settings;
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

                if (_recoveryParity)
                {
                    services.RemoveAll<IAuthorityPipelineArtifactsStage>();
                    services.AddScoped<IAuthorityPipelineArtifactsStage>(provider => new StopBeforePublicationArtifacts(
                        ActivatorUtilities.CreateInstance<AuthorityPipelineArtifactsStage>(provider), ArtifactGate));
                }
                else
                {
                    services.RemoveAll<IAuthorityPipelineWorkRepository>();
                    services.AddScoped<IAuthorityPipelineWorkRepository>(provider => new StopBeforeAckOutbox(
                        ActivatorUtilities.CreateInstance<DapperAuthorityPipelineWorkRepository>(provider), AckGate));
                }
                services.RemoveAll<IArchitectureVersionService>();
                services.AddScoped<IArchitectureVersionService>(provider =>
                    new PausedAdmissionVersionService(
                        ActivatorUtilities.CreateInstance<ArchitectureVersionService>(provider), PinGate));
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

    private sealed class PublicationArtifactGate
    {
        private int _armed;
        public TaskCompletionSource<Guid> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Arm() => Interlocked.Exchange(ref _armed, 1);
        public bool TryHold(Guid runId) => Interlocked.Exchange(ref _armed, 0) == 1 && Entered.TrySetResult(runId);
    }

    private sealed class StopBeforePublicationArtifacts(IAuthorityPipelineArtifactsStage inner, PublicationArtifactGate gate)
        : IAuthorityPipelineArtifactsStage
    {
        public async Task ExecuteAsync(AuthorityPipelineContext context, CancellationToken cancellationToken)
        {
            if (gate.TryHold(context.Run.RunId))
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            await inner.ExecuteAsync(context, cancellationToken);
        }
    }

    private sealed class WorkerAckGate
    {
        private int _held;
        public TaskCompletionSource<Guid> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool TryHold(Guid id) => Interlocked.Exchange(ref _held, 1) == 0 && Entered.TrySetResult(id);
    }

    private sealed class StopBeforeAckOutbox(IAuthorityPipelineWorkRepository inner, WorkerAckGate gate)
        : IAuthorityPipelineWorkRepository
    {
        public async Task MarkProcessedAsync(Guid outboxId, CancellationToken cancellationToken)
        {
            if (gate.TryHold(outboxId))
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            await inner.MarkProcessedAsync(outboxId, cancellationToken);
        }

        public Task EnqueueAsync(Guid runId, Guid tenantId, Guid workspaceId, Guid projectId, string payloadJson,
            CancellationToken cancellationToken = default) =>
            inner.EnqueueAsync(runId, tenantId, workspaceId, projectId, payloadJson, cancellationToken);
        public Task EnqueueAsync(Guid runId, Guid tenantId, Guid workspaceId, Guid projectId, string payloadJson,
            IDbConnection connection, IDbTransaction transaction, CancellationToken cancellationToken = default) =>
            inner.EnqueueAsync(runId, tenantId, workspaceId, projectId, payloadJson, connection, transaction, cancellationToken);
        public Task<IReadOnlyList<AuthorityPipelineWorkOutboxEntry>> DequeuePendingAsync(
            int maxBatch, int leaseDurationSeconds, CancellationToken cancellationToken) =>
            inner.DequeuePendingAsync(maxBatch, leaseDurationSeconds, cancellationToken);
        public Task RecordBackoffAfterProcessingFailureAsync(Guid outboxId, DateTime nextAttemptUtc,
            string failedAttemptErrorSummaryTruncatedTo400, CancellationToken cancellationToken) =>
            inner.RecordBackoffAfterProcessingFailureAsync(outboxId, nextAttemptUtc, failedAttemptErrorSummaryTruncatedTo400, cancellationToken);
        public Task RecordDeadLetterAsync(Guid outboxId, string failedAttemptErrorSummaryTruncatedTo400,
            CancellationToken cancellationToken) =>
            inner.RecordDeadLetterAsync(outboxId, failedAttemptErrorSummaryTruncatedTo400, cancellationToken);
        public Task<string?> ReadUniqueRetainedPayloadAsync(ProjectScopeKey scope, Guid runId, CancellationToken cancellationToken) =>
            inner.ReadUniqueRetainedPayloadAsync(scope, runId, cancellationToken);
        public Task<bool> TryReopenDeadLetterAsync(ProjectScopeKey scope, Guid runId, string retainedPayload, int generation,
            IDbConnection connection, IDbTransaction transaction, CancellationToken cancellationToken) =>
            inner.TryReopenDeadLetterAsync(scope, runId, retainedPayload, generation, connection, transaction, cancellationToken);
        public Task<bool> HasBoundManualRetryOperationAsync(ProjectScopeKey scope, Guid runId, int generation, CancellationToken ct) =>
            inner.HasBoundManualRetryOperationAsync(scope, runId, generation, ct);
        public Task<bool> CanContinueManualRetryAsync(ProjectScopeKey scope, AuthorityPipelineWorkOutboxEntry entry,
            IDbConnection? connection, IDbTransaction? transaction, CancellationToken ct, Guid? pendingManifest = null) =>
            inner.CanContinueManualRetryAsync(scope, entry, connection, transaction, ct, pendingManifest);
        public Task<AuthorityManualRetryCancellation> TryCancelManualRetryAsync(ProjectScopeKey scope, Guid runId,
            string failureReason, DateTime completedUtc, CancellationToken ct) =>
            inner.TryCancelManualRetryAsync(scope, runId, failureReason, completedUtc, ct);
        public Task<bool> FinishManualRetryDeliveryAsync(AuthorityPipelineWorkOutboxEntry entry, DateTime? nextAttemptUtc,
            string? error, CancellationToken ct, string? terminalRunFailure = null) =>
            inner.FinishManualRetryDeliveryAsync(entry, nextAttemptUtc, error, ct, terminalRunFailure);
        public Task<long> CountPendingAsync(CancellationToken cancellationToken = default) => inner.CountPendingAsync(cancellationToken);
        public Task<long> CountActionablePendingAsync(CancellationToken cancellationToken = default) =>
            inner.CountActionablePendingAsync(cancellationToken);
        public Task<long> CountDeadLetteredAsync(CancellationToken cancellationToken = default) => inner.CountDeadLetteredAsync(cancellationToken);
    }

    private sealed class AdmissionVersionPinGate
    {
        public TaskCompletionSource<Guid> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class PausedAdmissionVersionService(
        IArchitectureVersionService inner, AdmissionVersionPinGate gate) : IArchitectureVersionService
    {
        public async Task<ArchitectureVersionRecord> EnsureRunVersionPinnedAsync(
            ScopeContext scope, Guid runId, Guid architectureId, ArchitectureRequest request,
            ArchitectureKnowledgeModel? knowledgeModel = null, CancellationToken cancellationToken = default)
        {
            gate.Entered.TrySetResult(runId);
            await gate.Release.Task.WaitAsync(cancellationToken);
            return await inner.EnsureRunVersionPinnedAsync(
                scope, runId, architectureId, request, knowledgeModel, cancellationToken);
        }
    }

    private sealed class ConflictFixture : IFindingsOrchestrator
    {
        public volatile bool IncludeUnrelatedFailure;
        public bool IncludeConflict { get; set; } = true;

        public Task<FindingsSnapshot> GenerateFindingsSnapshotAsync(Guid runId, Guid contextSnapshotId,
            GraphSnapshot graphSnapshot, CancellationToken ct, FindingAnalysisContext? analysisContext = null)
        {
            var snapshot = new FindingsSnapshot
            {
                RunId = runId, FindingsSnapshotId = Guid.NewGuid(), ContextSnapshotId = contextSnapshotId,
                GraphSnapshotId = graphSnapshot.GraphSnapshotId, CreatedUtc = TimeProvider.System.GetUtcNow().UtcDateTime,
                GenerationStatus = IncludeConflict ? FindingsSnapshotGenerationStatus.PartiallyComplete
                    : FindingsSnapshotGenerationStatus.Complete,
                Findings = [CreateFinding("primary", "engine-a", "Retain the fixture rule")],
            };

            if (IncludeConflict)
                FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot,
                    [CreateFinding("alternate", "engine-b", "Change the fixture rule")], TimeProvider.System);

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
