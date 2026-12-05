using System.Data;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Host.Core.Hosted;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Serialization;
using ArchLucid.TestSupport;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
[Collection("ArchLucidEnvMutation")]
public sealed partial class SecureNowFullWorkerRestartSqlIntegrationTests(ITestOutputHelper output)
{
    private const string WorkerPathVariable = "ARCHLUCID_FULL_WORKER_REHEARSAL_DLL";
    private const string WorkerSqlName = "ArchLucid.FullWorkerRestartRehearsal";
    private const string PauseName = "ArchLucid.FullWorkerRestart.AfterPriorSnapshot";
    private const string CatalogPrefix = "ArchLucidTest_";
    private const string Subscription = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
    private const string FixtureStorageId = "/subscriptions/" + Subscription +
        "/resourceGroups/rehearsal/providers/Microsoft.Storage/storageAccounts/rehearsal";
    private const string FixtureReaderId = "acdd72a7-3385-48ef-bd42-f606fba81ae7";
    private const string FixturePrincipalId = "11111111-1111-4111-8111-111111111111";

    [SkippableFact]
    public async Task Actual_worker_keeps_required_failure_unsealed_and_publishes_complete_control_once()
    {
        string? workerSetting = Environment.GetEnvironmentVariable(WorkerPathVariable);
        Skip.If(string.IsNullOrWhiteSpace(workerSetting), "Only the opt-in SQL rehearsal builds and supplies the Worker.");
        string workerDll = Path.GetFullPath(workerSetting!);
        Assert.Equal("ArchLucid.Worker.dll", Path.GetFileName(workerDll));
        Assert.True(File.Exists(workerDll));
        FocusedBoundaryTestEvidence.Stage(output, "authority-fixture-bootstrap");
        var endpoint = RequireLoopback(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable)
            ?? Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable));
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(150));
        CancellationToken ct = budget.Token;
        await using AuthorityAdmissionOnlyFactory factory = new();
        var catalog = RequireLoopback(factory.SqlConnectionString);
        Assert.Equal(endpoint.DataSource, catalog.DataSource);
        Assert.True(catalog.InitialCatalog.StartsWith(CatalogPrefix, StringComparison.Ordinal)
            && Guid.TryParseExact(catalog.InitialCatalog[CatalogPrefix.Length..], "N", out _));
        catalog.Pooling = false;
        const string workerApplication = "ArchLucid.AuthorityWorkerRestartRehearsal";
        catalog.ApplicationName = workerApplication;
        string cs = catalog.ConnectionString;
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);

        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant, WorkspaceId = ScopeIds.DefaultWorkspace, ProjectId = ScopeIds.DefaultProject,
        };
        using IDisposable ambient = AmbientScopeContext.Push(scope);
        using IServiceScope readers = factory.Services.CreateScope();
        var runs = readers.ServiceProvider.GetRequiredService<IRunRepository>();
        var findings = readers.ServiceProvider.GetRequiredService<IFindingsSnapshotRepository>();
        var stages = new SqlAnalysisRecoveryRepository(new SqlConnectionFactory(cs), new FixtureScopeProvider(scope));
        await using SqlConnection sql = new(cs);
        await using SqlConnection barrier = new(cs);
        await sql.OpenAsync(ct);
        await barrier.OpenAsync(ct);
        FocusedBoundaryTestEvidence.Stage(output, "authority-seed-typed-inventory");
        Assert.NotEqual(Guid.Empty, await AuthorityGoldenCohortEvidenceTests.UploadInventoryAsync(client, ct));
        FocusedBoundaryTestEvidence.Stage(output, "authority-required-admission");
        Guid failedRun = await AdmitAsync("authority-restart-required");
        var findingsKey = new AnalysisRecoveryStageKey(ProjectScopeKey.From(scope), "authority", failedRun, "findings");
        var publicationKey = findingsKey with { Stage = "seal_and_publish" };
        const string pause = "ArchLucid.AuthorityWorkerRestart.BeforePublish";
        FocusedBoundaryTestEvidence.Stage(output, "authority-install-publish-barrier");
        Assert.Equal(0, Convert.ToInt32(await ScalarAsync(barrier, $"""
            DECLARE @status int;
            EXEC @status = sys.sp_getapplock @Resource = N'{pause}',
                @LockMode = N'Exclusive', @LockOwner = N'Session', @LockTimeout = 0;
            SELECT @status;
            """, ct)));
        await ScalarAsync(barrier, $"""
            CREATE TRIGGER dbo.ArchLucidAuthorityRestartPause ON dbo.AnalysisStageRecovery AFTER INSERT, UPDATE AS
            BEGIN
                SET NOCOUNT ON;
                IF EXISTS (SELECT 1 FROM inserted WHERE TenantId = '{scope.TenantId:D}'
                    AND WorkspaceId = '{scope.WorkspaceId:D}' AND ProjectId = '{scope.ProjectId:D}' AND RunId = '{failedRun:D}'
                    AND Pipeline = N'authority' AND Stage = N'seal_and_publish' AND State = N'running')
                BEGIN
                    DECLARE @status int;
                    EXEC @status = sys.sp_getapplock @Resource = N'{pause}',
                        @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 30000;
                    IF @status < 0 THROW 51001, 'The Authority rehearsal SQL pause expired', 1;
                END
            END;
            """, ct);
        int blocker = Convert.ToInt32(await ScalarAsync(barrier, "SELECT @@SPID;", ct));

        FocusedBoundaryTestEvidence.Stage(output, "authority-first-worker-checkpoint");
        using Process original = StartWorker(workerDll, cs, authority: true);
        int originalPid = original.Id;
        string[] retained;
        try
        {
            await WaitForAsync(original, async () => (int)(await ScalarAsync(sql, $"""
                SELECT COUNT(*) FROM sys.dm_exec_requests request
                INNER JOIN sys.dm_exec_sessions session ON request.session_id = session.session_id
                WHERE request.blocking_session_id = {blocker:D} AND request.database_id = DB_ID()
                  AND session.program_name = N'{workerApplication}';
                """, ct) ?? 0) > 0, "the first Authority Worker did not pause immediately before publication", ct);
            FocusedBoundaryTestEvidence.Stage(output, "authority-before-stop-known-finding");
            var originalRun = Assert.IsType<RunRecord>(await runs.GetByIdAsync(scope, failedRun, ct));
            var originalSnapshotId = Assert.IsType<Guid>(originalRun.FindingsSnapshotId);
            var originalSnapshot = await findings.GetByIdAsync(scope, originalSnapshotId, ct);
            Assert.NotNull(originalSnapshot);
            Assert.Empty(originalSnapshot.EngineFailures);
            Assert.Single(originalSnapshot.Findings, finding =>
                finding.EngineType == AuthorityGoldenCohortEvidenceTests.Engine &&
                finding.FindingType == AuthorityGoldenCohortEvidenceTests.FindingType);
            retained = originalSnapshot.Findings.Select(finding => finding.FindingId).Order(StringComparer.Ordinal).ToArray();
            FocusedBoundaryTestEvidence.Stage(output, "authority-hard-stop");
            original.Kill(entireProcessTree: true);
            await original.WaitForExitAsync(ct);
            Assert.NotEqual(0, original.ExitCode);
        }
        finally
        {
            await StopAsync(original);
        }

        await ScalarAsync(barrier, $"""
            EXEC sys.sp_releaseapplock @Resource = N'{pause}', @LockOwner = N'Session';
            DROP TRIGGER dbo.ArchLucidAuthorityRestartPause;
            """, ct);
        FocusedBoundaryTestEvidence.Stage(output, "authority-killed-rollback");
        Assert.Null(await stages.ReadAsync(publicationKey, ct));
        Assert.Null((await runs.GetByIdAsync(scope, failedRun, ct))?.GoldenManifestId);

        FocusedBoundaryTestEvidence.Stage(output, "authority-read-checkpoint");
        AnalysisRecoveryClaim saved = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(findingsKey, ct));
        Assert.Equal("succeeded", saved.State);
        Assert.Equal(1, saved.Attempts);
        Guid snapshotId = Guid.Parse(saved.ResultReference!);
        Assert.NotEqual(Guid.Empty, snapshotId);
        FocusedBoundaryTestEvidence.Stage(output, "authority-checkpoint-storage");
        Assert.Equal(1, await FixtureSqlAsync("""
            SELECT COUNT(*) FROM dbo.FindingsSnapshots
            WHERE TenantId = @tenant AND WorkspaceId = @workspace AND ProjectId = @project
              AND RunId = @run AND FindingsSnapshotId = @snapshot;
            """, failedRun, snapshotId));
        FocusedBoundaryTestEvidence.Stage(output, "authority-checkpoint-run-link");
        Assert.Equal(snapshotId, (await runs.GetByIdAsync(scope, failedRun, ct))?.FindingsSnapshotId);

        FocusedBoundaryTestEvidence.Stage(output, "authority-checkpoint-repository-read");
        var before = await findings.GetByIdAsync(scope, snapshotId, ct);
        FocusedBoundaryTestEvidence.Stage(output, "authority-checkpoint-repository-projection");
        Assert.NotNull(before);
        FocusedBoundaryTestEvidence.Stage(output, "authority-checkpoint-engine-baseline");
        Assert.Empty(before.EngineFailures);
        FocusedBoundaryTestEvidence.Stage(output, "authority-checkpoint-findings-baseline");
        Assert.Equal(retained, before.Findings.Select(finding => finding.FindingId).Order(StringComparer.Ordinal).ToArray());
        FocusedBoundaryTestEvidence.Stage(output, "authority-install-partial-fixture");
        // The process is gone and the publish claim rolled back. Only this disposable catalog
        // receives the synthetic partial result before the replacement takes the delivery.
        const FindingsSnapshotGenerationStatus partialStatus = FindingsSnapshotGenerationStatus.PartiallyComplete;
        const string failedEngine = "fixture-required-engine";
        string failuresJson = JsonEntitySerializer.Serialize(new[]
        {
            new FindingEngineFailure
            {
                EngineType = failedEngine,
                Category = "Security",
                ErrorMessage = "fixture",
                ExceptionType = "FixtureFailure"
            }
        });
        // The relational header stores the name, while the entity JSON stores the enum number.
        // The scoped repository hydrates the status from the JSON, so update both representations.
        Assert.Equal(1, await FixtureSqlAsync("""
            UPDATE dbo.FindingsSnapshots SET GenerationStatus = @statusName,
                FindingsJson = JSON_MODIFY(
                    JSON_MODIFY(FindingsJson, 'strict $.GenerationStatus', @statusCode),
                    'strict $.EngineFailures', JSON_QUERY(@failures))
            WHERE TenantId = @tenant AND WorkspaceId = @workspace AND ProjectId = @project
              AND RunId = @run AND FindingsSnapshotId = @snapshot;
            SELECT @@ROWCOUNT;
            """, failedRun, snapshotId,
            [
                new("@statusName", SqlDbType.NVarChar, 32) { Value = partialStatus.ToString() },
                new("@statusCode", SqlDbType.Int) { Value = (int)partialStatus },
                new("@failures", SqlDbType.NVarChar, -1) { Value = failuresJson }
            ]));
        await AssertPartialSnapshotAsync();
        // Fast-forward only lease wall time for the confirmed-dead process in this synthetic catalog.
        Assert.Equal(1, await FixtureSqlAsync("""
            UPDATE dbo.AuthorityPipelineWorkOutbox SET LockedUntilUtc = SYSUTCDATETIME()
            WHERE TenantId = @tenant AND WorkspaceId = @workspace AND ProjectId = @project AND RunId = @run AND ProcessedUtc IS NULL;
            SELECT @@ROWCOUNT;
            """, failedRun));

        FocusedBoundaryTestEvidence.Stage(output, "authority-replacement-worker");
        using Process replacement = StartWorker(workerDll, cs, authority: true);
        try
        {
            Assert.NotEqual(originalPid, replacement.Id);
            await WaitForAsync(replacement, async () => await FixtureSqlAsync("""
                SELECT COUNT(*) FROM dbo.AuthorityPipelineWorkOutbox WHERE TenantId = @tenant AND WorkspaceId = @workspace
                  AND ProjectId = @project AND RunId = @run AND DeadLetteredUtc IS NOT NULL;
                """, failedRun) == 1, "the replacement did not reject the recovered required failure", ct);
            FocusedBoundaryTestEvidence.Stage(output, "authority-required-rejection-reason");
            Assert.Equal(1, await FixtureSqlAsync("""
                SELECT COUNT(*) FROM dbo.AuthorityPipelineWorkOutbox WHERE TenantId = @tenant AND WorkspaceId = @workspace
                  AND ProjectId = @project AND RunId = @run AND LastAttemptError LIKE N'%(incomplete_findings)%';
                """, failedRun));
            FocusedBoundaryTestEvidence.Stage(output, "authority-required-unsealed");
            Assert.Null(await stages.ReadAsync(publicationKey, ct));
            var stillSaved = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(findingsKey, ct));
            Assert.Equal(saved.Fence, stillSaved.Fence);
            Assert.Equal(saved.ResultReference, stillSaved.ResultReference);
            await AssertPartialSnapshotAsync();
            Assert.Null((await runs.GetByIdAsync(scope, failedRun, ct))?.GoldenManifestId);

            FocusedBoundaryTestEvidence.Stage(output, "authority-control-admission");
            Guid control = await AdmitAsync("authority-restart-complete");
            var controlKey = publicationKey with { RunId = control };
            FocusedBoundaryTestEvidence.Stage(output, "authority-control-publication");
            await WaitForAsync(replacement, async () => await FixtureSqlAsync("""
                SELECT COUNT(*) FROM dbo.AuthorityPipelineWorkOutbox WHERE TenantId = @tenant AND WorkspaceId = @workspace
                  AND ProjectId = @project AND RunId = @run AND ProcessedUtc IS NOT NULL AND DeadLetteredUtc IS NULL;
                """, control) == 1, "the complete control Worker job did not finish", ct);
            FocusedBoundaryTestEvidence.Stage(output, "authority-control-seal");
            var controlSeal = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(controlKey, ct));
            Assert.Equal("succeeded", controlSeal.State);
            Assert.Equal(1, controlSeal.Attempts);
            Assert.Equal(Guid.Parse(controlSeal.ResultReference!), (await runs.GetByIdAsync(scope, control, ct))?.GoldenManifestId);
            Assert.Equal(1, await FixtureSqlAsync("""
                UPDATE dbo.AuthorityPipelineWorkOutbox SET ProcessedUtc = NULL, LockedUntilUtc = NULL, NextAttemptUtc = NULL
                WHERE TenantId = @tenant AND WorkspaceId = @workspace AND ProjectId = @project AND RunId = @run
                  AND ProcessedUtc IS NOT NULL AND DeadLetteredUtc IS NULL;
                SELECT @@ROWCOUNT;
                """, control));
            FocusedBoundaryTestEvidence.Stage(output, "authority-control-redelivery");
            await WaitForAsync(replacement, async () => await FixtureSqlAsync("""
                SELECT COUNT(*) FROM dbo.AuthorityPipelineWorkOutbox WHERE TenantId = @tenant AND WorkspaceId = @workspace
                  AND ProjectId = @project AND RunId = @run AND ProcessedUtc IS NOT NULL AND DeadLetteredUtc IS NULL;
                """, control) == 1, "the Worker did not acknowledge the exact control redelivery", ct);
            FocusedBoundaryTestEvidence.Stage(output, "authority-control-redelivery-fence");
            var redelivered = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(controlKey, ct));
            Assert.Equal(controlSeal.Fence, redelivered.Fence);
            Assert.Equal(1, redelivered.Attempts);
            Assert.Equal(controlSeal.ResultReference, redelivered.ResultReference);
        }
        finally
        {
            await StopAsync(replacement);
        }

        async Task<Guid> AdmitAsync(string id)
        {
            using var response = await client.PostAsJsonAsync("/v1/architecture/request/async",
                AuthorityGoldenCohortEvidenceTests.CreateRequest(id), ct);
            string stage = id == "authority-restart-required" ? "authority-required-admission" : "authority-control-admission";
            FocusedBoundaryTestEvidence.ExpectStatus(output, stage, HttpStatusCode.Accepted, response);
            string operation = response.Headers.Location?.OriginalString.Split('/').Last() ?? string.Empty;
            Assert.StartsWith("run:", operation, StringComparison.Ordinal);
            return Guid.Parse(operation[4..]);
        }

        async Task AssertPartialSnapshotAsync()
        {
            var partial = await findings.GetByIdAsync(scope, snapshotId, ct);
            Assert.NotNull(partial);
            Assert.Equal(partialStatus, partial.GenerationStatus);
            Assert.Equal(failedEngine, Assert.Single(partial.EngineFailures).EngineType);
            Assert.Equal(retained, partial.Findings.Select(finding => finding.FindingId).Order(StringComparer.Ordinal).ToArray());
        }

        async Task<int> FixtureSqlAsync(string text, Guid run, Guid? snapshot = null, SqlParameter[]? fixtureParameters = null)
        {
            await using SqlCommand command = new(text, sql) { CommandTimeout = 10 };
            command.Parameters.AddWithValue("@tenant", scope.TenantId);
            command.Parameters.AddWithValue("@workspace", scope.WorkspaceId);
            command.Parameters.AddWithValue("@project", scope.ProjectId);
            command.Parameters.AddWithValue("@run", run);
            if (snapshot is Guid key)
                command.Parameters.AddWithValue("@snapshot", key);
            if (fixtureParameters is not null)
                command.Parameters.AddRange(fixtureParameters);
            return Convert.ToInt32(await command.ExecuteScalarAsync(ct));
        }
    }

    [SkippableFact]
    public Task Actual_worker_restarts_from_a_durable_secure_now_checkpoint() =>
        VerifySecureNowRestartAsync(dependencyAware: false);

    [SkippableFact]
    public Task Actual_worker_restarts_and_reuses_verified_secure_now_paths() =>
        VerifySecureNowRestartAsync(dependencyAware: true);

    [SkippableFact]
    public async Task Actual_worker_checks_negative_reuse_against_independent_full_captures()
    {
        string? workerSetting = Environment.GetEnvironmentVariable(WorkerPathVariable);
        Skip.If(string.IsNullOrWhiteSpace(workerSetting), "Only the opt-in SQL rehearsal builds and supplies the Worker.");
        string workerDll = Path.GetFullPath(workerSetting!);
        Assert.Equal("ArchLucid.Worker.dll", Path.GetFileName(workerDll));
        Assert.True(File.Exists(workerDll), "Build the actual Worker before the rehearsal.");

        FocusedBoundaryTestEvidence.Stage(output, "equivalence-fixture-bootstrap");
        var endpoint = RequireLoopback(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable)
            ?? Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable));
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(150));
        CancellationToken ct = budget.Token;
        await using CaptureOnlyFactory factory = new();
        var catalog = RequireLoopback(factory.SqlConnectionString);
        Assert.Equal(endpoint.DataSource, catalog.DataSource);
        Assert.True(catalog.InitialCatalog.StartsWith(CatalogPrefix, StringComparison.Ordinal)
            && Guid.TryParseExact(catalog.InitialCatalog[CatalogPrefix.Length..], "N", out _));
        catalog.Pooling = false;
        catalog.ApplicationName = WorkerSqlName;
        string cs = catalog.ConnectionString;
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        Assert.False(factory.Services.GetRequiredService<IOptionsMonitor<AnalysisStageExecutionOptions>>()
            .CurrentValue.EnableDurableSecureNowRecovery);
        using IServiceScope readers = factory.Services.CreateScope();
        var inventory = readers.ServiceProvider.GetRequiredService<IAzureInventorySnapshotRepository>();
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant, WorkspaceId = ScopeIds.DefaultWorkspace, ProjectId = ScopeIds.DefaultProject,
        };
        var project = ProjectScopeKey.From(scope);
        var connections = new SqlConnectionFactory(cs);
        var scopeProvider = new FixtureScopeProvider(scope);
        var jobs = new SqlSecureNowAnalysisRecoveryJobs(connections, scopeProvider);
        var checkpoints = new SqlAnalysisRecoveryRepository(connections, scopeProvider);
        ISecurityEvidencePathRepository paths = new SqlSecurityEvidencePathRepository(connections);
        ISecurityEvidencePathSearchCoverageRepository coverage = new SqlSecurityEvidencePathSearchCoverageRepository(connections);
        string pin = WorkerSecureNowRecoveryPin(workerDll, dependencyAware: true);
        using Process worker = StartWorker(workerDll, cs, dependencyAware: true);
        try
        {
            FocusedBoundaryTestEvidence.Stage(output, "equivalence-private-full");
            var original = await NewCompleteCaptureAsync(publicNetwork: false);
            var originalReceipt = await RunCompleteAsync(original.SnapshotId, forceFull: true, expectedPrior: null);
            Assert.Empty(await ReadReachabilityAsync(original.SnapshotId));

            FocusedBoundaryTestEvidence.Stage(output, "equivalence-exposure-added");
            var exposed = await NewCompleteCaptureAsync(publicNetwork: true);
            var exposedReceipt = await RunCompleteAsync(exposed.SnapshotId, forceFull: false, original.SnapshotId);
            var observed = Assert.Single(await ReadReachabilityAsync(exposed.SnapshotId));
            Assert.Equal("internet://public-exposure", observed.From);
            Assert.Equal("public-network-access", observed.Edge);
            Assert.Equal(FixtureStorageId, observed.To, StringComparer.OrdinalIgnoreCase);
            Assert.Equal(ProvenanceKind.ObservedFact, observed.Provenance);

            FocusedBoundaryTestEvidence.Stage(output, "equivalence-exposure-full-control");
            var exposedControl = await NewCompleteCaptureAsync(publicNetwork: true);
            var exposedControlReceipt = await RunCompleteAsync(exposedControl.SnapshotId, forceFull: true, exposed.SnapshotId);
            Assert.Equal(exposedReceipt.Evidence, exposedControlReceipt.Evidence);
            Assert.Equal(exposedReceipt.Configuration, exposedControlReceipt.Configuration);
            Assert.Equal(observed, Assert.Single(await ReadReachabilityAsync(exposedControl.SnapshotId)));

            FocusedBoundaryTestEvidence.Stage(output, "equivalence-exposure-removed");
            var closed = await NewCompleteCaptureAsync(publicNetwork: false);
            var closedReceipt = await RunCompleteAsync(closed.SnapshotId, forceFull: false, exposedControl.SnapshotId);
            Assert.Equal(originalReceipt.Evidence, closedReceipt.Evidence);
            Assert.Equal(originalReceipt.Configuration, closedReceipt.Configuration);
            Assert.Empty(await ReadReachabilityAsync(closed.SnapshotId));

            FocusedBoundaryTestEvidence.Stage(output, "equivalence-identity-changed");
            var identity = await NewCompleteCaptureAsync(publicNetwork: false, grantReader: true);
            var identityDetail = await inventory.TryGetSnapshotDetailAsync(scope, identity.SnapshotId, ct);
            Assert.NotNull(identityDetail);
            var assignment = Assert.Single(identityDetail.RoleAssignments);
            Assert.Equal(FixturePrincipalId, assignment.PrincipalId);
            Assert.Equal(FixtureReaderId, assignment.RoleDefinitionId);
            var identityReceipt = await RunCompleteAsync(identity.SnapshotId, forceFull: false, closed.SnapshotId);
            Assert.Equal(originalReceipt.Configuration, identityReceipt.Configuration);
            Assert.Empty(await ReadReachabilityAsync(identity.SnapshotId));

            FocusedBoundaryTestEvidence.Stage(output, "equivalence-incomplete-matching-hash");
            var partial = await NewCompleteCaptureAsync(publicNetwork: false, grantReader: true);
            Assert.Equal(identity.ContentHashSha256, partial.ContentHashSha256);
            await using (SqlConnection sql = new(cs))
            {
                await sql.OpenAsync(ct);
                // Change only the completeness metadata of this new, unadmitted capture in the owned test catalog.
                await using SqlCommand markIncomplete = new("""
                    UPDATE dbo.AzureInventorySnapshots SET CompletenessScore = 0
                    WHERE TenantId=@tenant AND WorkspaceId=@workspace AND ProjectId=@project
                      AND SnapshotId=@snapshot AND CompletenessScore=1;
                    """, sql) { CommandTimeout = 10 };
                markIncomplete.Parameters.AddWithValue("@tenant", scope.TenantId);
                markIncomplete.Parameters.AddWithValue("@workspace", scope.WorkspaceId);
                markIncomplete.Parameters.AddWithValue("@project", scope.ProjectId);
                markIncomplete.Parameters.AddWithValue("@snapshot", partial.SnapshotId);
                Assert.Equal(1, await markIncomplete.ExecuteNonQueryAsync(ct));
            }
            var marked = await inventory.TryGetBySnapshotIdAsync(scope, partial.SnapshotId, ct);
            Assert.NotNull(marked);
            Assert.Equal(0m, marked.CompletenessScore);
            Assert.Equal(identity.ContentHashSha256, marked.ContentHashSha256);
            await RunJobAsync(partial.SnapshotId, forceFull: false, expectedOutcome: "failed");
            await RequirePriorAsync(partial.SnapshotId, identity.SnapshotId);
            var rejected = Assert.IsType<AnalysisRecoveryClaim>(await checkpoints.ReadAsync(Key(partial.SnapshotId, "job"), ct));
            Assert.Equal("failed", rejected.State);
            Assert.Equal("incomplete_or_stale_inventory", rejected.CoverageReason);
            Assert.Null(rejected.ResultReference);
            Assert.Null(await checkpoints.ReadAsync(Key(partial.SnapshotId, "securenow.carry_forward"), ct));
            Assert.Null(await checkpoints.ReadAsync(Key(partial.SnapshotId, "securenow.reachability"), ct));
            Assert.Empty(await paths.ListBySnapshotAsync(ProjectSnapshotScopeKey.Create(project, partial.SnapshotId), ct));
            Assert.Equal(observed, Assert.Single(await ReadReachabilityAsync(exposed.SnapshotId)));
        }
        finally
        {
            await StopAsync(worker);
        }

        AnalysisRecoveryStageKey Key(Guid snapshot, string stage) => new(project, "securenow", snapshot, stage);

        async Task<AzureInventorySnapshotRecord> NewCompleteCaptureAsync(bool publicNetwork, bool grantReader = false)
        {
            Guid snapshot = await UploadFixtureAsync(client, ct, publicNetwork, grantReader);
            AzureInventorySnapshotRecord? captured = null;
            await WaitForAsync(worker, async () =>
            {
                captured = await inventory.TryGetBySnapshotIdAsync(scope, snapshot, ct);
                return captured is { CaptureStatus: AzureInventoryCaptureStatus.Succeeded,
                    ResourceCount: 1, CompletenessScore: 1m, WarningCount: 0, ErrorCount: 0, ContentHashSha256.Length: 32 };
            }, "the synthetic capture did not materialize completely", ct);
            return Assert.IsType<AzureInventorySnapshotRecord>(captured);
        }

        async Task RunJobAsync(Guid snapshot, bool forceFull, string expectedOutcome)
        {
            Assert.Null(await jobs.TryGetAsync(project, snapshot, ct));
            Assert.Empty(await paths.ListBySnapshotAsync(ProjectSnapshotScopeKey.Create(project, snapshot), ct));
            var now = DateTime.UtcNow;
            await jobs.AdmitAsync(project, snapshot, Subscription, forceFull, pin, now, now.AddMinutes(4), ct);
            await WaitForAsync(worker, async () =>
            {
                string? outcome = (await jobs.TryGetAsync(project, snapshot, ct))?.Outcome;
                if (outcome is null)
                    return false;
                Assert.Equal(expectedOutcome, outcome);
                return true;
            }, "the Worker did not finish the selected equivalence job", ct);
        }

        async Task RequirePriorAsync(Guid snapshot, Guid? expectedPrior)
        {
            var prior = Assert.IsType<AnalysisRecoveryClaim>(await checkpoints.ReadAsync(Key(snapshot, "securenow.prior_snapshot"), ct));
            Assert.Equal("succeeded", prior.State);
            Assert.Equal(expectedPrior, JsonSerializer.Deserialize<Guid?>(Assert.IsType<string>(prior.ResultReference)));
        }

        async Task<SecureNowDependencyReceipt> RunCompleteAsync(Guid snapshot, bool forceFull, Guid? expectedPrior)
        {
            await RunJobAsync(snapshot, forceFull, expectedOutcome: "succeeded");
            await RequirePriorAsync(snapshot, expectedPrior);
            var plan = Assert.IsType<AnalysisRecoveryClaim>(await checkpoints.ReadAsync(Key(snapshot, "securenow.reuse_plan"), ct));
            Assert.Equal("succeeded", plan.State);
            Assert.Equal("full_recompute", JsonSerializer.Deserialize<string>(Assert.IsType<string>(plan.ResultReference)));
            Assert.Null(await checkpoints.ReadAsync(Key(snapshot, "securenow.carry_forward"), ct));
            Assert.Equal("succeeded", (await checkpoints.ReadAsync(Key(snapshot, "securenow.reachability"), ct))?.State);
            var receipt = RequireDependencyReceipt(
                Assert.IsType<AnalysisRecoveryClaim>(await checkpoints.ReadAsync(Key(snapshot, "job"), ct)), snapshot);
            Assert.Null(receipt.PriorSnapshotId);
            Assert.Null(receipt.PriorPathReceiptSha256);
            Assert.Empty(await coverage.ListBySnapshotAsync(scope, snapshot, ct));
            return receipt;
        }

        async Task<List<(string From, string Edge, string To, ProvenanceKind Provenance)>> ReadReachabilityAsync(Guid snapshot)
        {
            var rows = await paths.ListWithHopsBySnapshotAsync(ProjectSnapshotScopeKey.Create(project, snapshot), ct);
            return rows.Where(row => row.Path.PathKind == PathKind.IntendedReachability).Select(row =>
            {
                Assert.Equal(snapshot, row.Path.SnapshotId);
                var hop = Assert.Single(row.Hops);
                Assert.Equal(1, hop.HopOrdinal);
                Assert.StartsWith($"snapshot:{snapshot:D}:", hop.EvidenceReference, StringComparison.Ordinal);
                return (hop.FromNodeId, hop.EdgeType, hop.ToNodeId, hop.ProvenanceKind);
            }).ToList();
        }
    }

    private async Task VerifySecureNowRestartAsync(bool dependencyAware)
    {
        string? workerSetting = Environment.GetEnvironmentVariable(WorkerPathVariable);
        Skip.If(string.IsNullOrWhiteSpace(workerSetting), "Only the opt-in SQL rehearsal builds and supplies the Worker.");
        string workerDll = Path.GetFullPath(workerSetting!);
        Assert.Equal("ArchLucid.Worker.dll", Path.GetFileName(workerDll));
        Assert.True(File.Exists(workerDll), "Build the actual Worker before the rehearsal.");

        var endpoint = RequireLoopback(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable)
            ?? Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable));
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(150));
        CancellationToken ct = budget.Token;
        FocusedBoundaryTestEvidence.Stage(output, "fixture-bootstrap");
        await using CaptureOnlyFactory factory = new();
        var catalog = RequireLoopback(factory.SqlConnectionString);
        Assert.Equal(endpoint.DataSource, catalog.DataSource);
        Assert.True(catalog.InitialCatalog.StartsWith(CatalogPrefix, StringComparison.Ordinal)
            && Guid.TryParseExact(catalog.InitialCatalog[CatalogPrefix.Length..], "N", out _),
            "The pause trigger belongs only in the API test factory's unique catalog.");
        catalog.Pooling = false;
        catalog.ApplicationName = WorkerSqlName;
        string cs = catalog.ConnectionString;

        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        Assert.False(factory.Services.GetRequiredService<IOptionsMonitor<AnalysisStageExecutionOptions>>()
            .CurrentValue.EnableDurableSecureNowRecovery);
        FocusedBoundaryTestEvidence.Stage(output, "fixture-materialization");
        Guid snapshot = await UploadFixtureAsync(client, ct);
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant, WorkspaceId = ScopeIds.DefaultWorkspace, ProjectId = ScopeIds.DefaultProject,
        };
        var project = ProjectScopeKey.From(scope);
        var connections = new SqlConnectionFactory(cs);
        var provider = new FixtureScopeProvider(scope);
        var stages = new SqlAnalysisRecoveryRepository(connections, provider);
        var jobs = new SqlSecureNowAnalysisRecoveryJobs(connections, provider);
        var jobKey = new AnalysisRecoveryStageKey(project, "securenow", snapshot, "job");
        var priorKey = jobKey with { Stage = "securenow.prior_snapshot" };
        var laterKey = jobKey with { Stage = "securenow.privilege" };

        await using SqlConnection observer = new(cs);
        await observer.OpenAsync(ct);
        await WaitForAsync(null, async () => (int)(await ScalarAsync(observer, """
            SELECT COUNT(*) FROM dbo.AzureInventorySnapshots
            WHERE SnapshotId = @snapshot AND CaptureStatus = 1 AND ResourceCount > 0;
            """, ct, snapshot) ?? 0) == 1, "the extractor did not materialize the fixture", ct);
        Assert.Null(await jobs.TryGetAsync(project, snapshot, ct));
        Assert.Null(await stages.ReadAsync(priorKey, ct));

        FocusedBoundaryTestEvidence.Stage(output, "job-admission");
        await using SqlConnection barrier = new(cs);
        await barrier.OpenAsync(ct);
        await InstallPauseAsync(barrier, scope, snapshot, ct);
        int blocker = Convert.ToInt32(await ScalarAsync(barrier, "SELECT @@SPID;", ct));
        var admittedAt = DateTime.UtcNow;
        string pin = WorkerSecureNowRecoveryPin(workerDll, dependencyAware);
        var admitted = await jobs.AdmitAsync(project, snapshot, Subscription, true, pin,
            admittedAt, admittedAt.AddMinutes(4), ct);

        FocusedBoundaryTestEvidence.Stage(output, "first-worker-checkpoint");
        using Process original = StartWorker(workerDll, cs, dependencyAware: dependencyAware);
        try
        {
            await WaitForAsync(original, async () => (int)(await ScalarAsync(observer, $"""
                SELECT COUNT(*) FROM sys.dm_exec_requests request
                INNER JOIN sys.dm_exec_sessions session ON request.session_id = session.session_id
                WHERE request.blocking_session_id = {blocker:D}
                  AND request.database_id = DB_ID() AND session.program_name = N'{WorkerSqlName}';
                """, ct) ?? 0) > 0, "the first Worker did not reach the post-checkpoint SQL pause", ct);
            var prior = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(priorKey, ct));
            var interrupted = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(jobKey, ct));
            Assert.Equal("succeeded", prior.State);
            Assert.Equal(1, prior.Attempts);
            Assert.Equal("running", interrupted.State);
            Assert.NotNull(interrupted.Owner);
            Assert.Null((await jobs.TryGetAsync(project, snapshot, ct))?.Outcome);
            DateTime checkpointTime = Assert.IsType<DateTime>(await PriorUpdateAsync(observer, snapshot, ct));
            Assert.False(original.HasExited);
            int firstPid = original.Id;
            FocusedBoundaryTestEvidence.Stage(output, "hard-stop");
            original.Kill(entireProcessTree: true);
            await original.WaitForExitAsync(ct);
            Assert.NotEqual(0, original.ExitCode);
            output.WriteLine("The real Worker was killed while paused after a committed checkpoint.");

            await ScalarAsync(barrier, $"""
                EXEC sys.sp_releaseapplock @Resource = N'{PauseName}', @LockOwner = N'Session';
                DROP TRIGGER dbo.ArchLucidFullWorkerRehearsalPause;
                """, ct);

            if (dependencyAware)
            {
                FocusedBoundaryTestEvidence.Stage(output, "dependency-dead-owner-lease");
                // The original process has exited. Move only that fenced lease's clock in this
                // disposable catalog, leaving deadline, owner, attempts and checkpoint bytes intact.
                await using SqlCommand expire = observer.CreateCommand();
                expire.CommandTimeout = 10;
                expire.CommandText = """
                    UPDATE dbo.AnalysisStageRecovery
                    SET LeaseUntilUtc = DATEADD(second, -1, SYSUTCDATETIME())
                    WHERE TenantId = @tenant AND WorkspaceId = @workspace AND ProjectId = @project
                      AND Pipeline = N'securenow' AND RunId = @snapshot AND Stage = N'job'
                      AND State = N'running' AND Owner = @owner AND Fence = @fence;
                    SELECT @@ROWCOUNT;
                    """;
                expire.Parameters.Add("@tenant", System.Data.SqlDbType.UniqueIdentifier).Value = scope.TenantId;
                expire.Parameters.Add("@workspace", System.Data.SqlDbType.UniqueIdentifier).Value = scope.WorkspaceId;
                expire.Parameters.Add("@project", System.Data.SqlDbType.UniqueIdentifier).Value = scope.ProjectId;
                expire.Parameters.Add("@snapshot", System.Data.SqlDbType.UniqueIdentifier).Value = snapshot;
                expire.Parameters.Add("@owner", System.Data.SqlDbType.UniqueIdentifier).Value = interrupted.Owner!.Value;
                expire.Parameters.Add("@fence", System.Data.SqlDbType.BigInt).Value = interrupted.Fence;
                Assert.Equal(1, Assert.IsType<int>(await expire.ExecuteScalarAsync(ct)));
                FocusedBoundaryTestEvidence.Stage(output, "dependency-pending-discovery");
                var eligible = Assert.Single(await jobs.ListPendingAsync(scope.TenantId, ct),
                    job => job.SnapshotId == snapshot);
                Assert.Equal(admitted.InputVersion, eligible.InputVersion);
                Assert.Equal(admitted.DeadlineUtc, eligible.DeadlineUtc);
            }

            if (!dependencyAware)
                await ObserveNaturalLeaseAsync(interrupted, "before-start");

            FocusedBoundaryTestEvidence.Stage(output, "replacement-worker-recovery");
            int hostLeaseAcquired = 0;
            int checkpointReused = 0;
            string reuseMessage = $"Reused SecureNow analysis checkpoint. SnapshotId={snapshot:D} Stage=securenow.prior_snapshot";
            using Process replacement = StartWorker(workerDll, cs, line =>
            {
                if (line.Contains("Acquired host leader lease hosted:securenow-analysis-recovery for instance ", StringComparison.Ordinal))
                    Interlocked.Exchange(ref hostLeaseAcquired, 1);
                if (line.Contains(reuseMessage, StringComparison.Ordinal))
                    Interlocked.Exchange(ref checkpointReused, 1);
            }, dependencyAware: dependencyAware);
            try
            {
                Assert.NotEqual(firstPid, replacement.Id);
                await WaitForAsync(replacement, async () =>
                {
                    string? outcome = (await jobs.TryGetAsync(project, snapshot, ct))?.Outcome;
                    Assert.True(outcome is null or "succeeded", $"The replacement recorded non-success: {outcome}.");
                    return outcome == "succeeded";
                }, "the replacement Worker did not complete the original admission", ct);

                FocusedBoundaryTestEvidence.Stage(output, "durability-and-fencing");
                var finished = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(jobKey, ct));
                var reused = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(priorKey, ct));
                var later = Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(laterKey, ct));
                var completed = await jobs.TryGetAsync(project, snapshot, ct);
                Assert.NotNull(completed);
                Assert.Equal(admitted.AdmittedUtc, completed.AdmittedUtc);
                Assert.Equal(admitted.DeadlineUtc, completed.DeadlineUtc);
                Assert.Equal(pin, completed.InputVersion);
                Assert.Equal(admitted.FullRecompute, completed.FullRecompute);
                Assert.Equal("succeeded", reused.State);
                Assert.Equal(prior.ResultReference, reused.ResultReference);
                Assert.Equal(prior.Attempts, reused.Attempts);
                Assert.Equal(prior.Fence, reused.Fence);
                Assert.Equal(checkpointTime, Assert.IsType<DateTime>(await PriorUpdateAsync(observer, snapshot, ct)));
                Assert.Equal("succeeded", later.State);
                Assert.Equal("succeeded", finished.State);
                Assert.Equal(interrupted.Fence + 1, finished.Fence);
                Assert.Equal(interrupted.Attempts + 1, finished.Attempts);
                if (!dependencyAware)
                    Assert.Equal(snapshot.ToString("D"), finished.ResultReference);
                Assert.False(await stages.CompleteAsync(jobKey, interrupted.Owner!.Value, interrupted.Fence, "stale", null, ct));
                Assert.Equal(1, Assert.IsType<int>(await ScalarAsync(observer, """
                    SELECT COUNT(*) FROM dbo.SecureNowAnalysisRecoveryJobs WHERE SnapshotId = @snapshot;
                    """, ct, snapshot)));
                Assert.Equal("succeeded", (await jobs.TryGetAsync(project, snapshot, ct))?.Outcome);
                Assert.DoesNotContain(await jobs.ListPendingAsync(scope.TenantId, ct),
                    row => row.SnapshotId == snapshot);
                output.WriteLine("A different Worker retained the checkpoint and original admission, and fenced the old owner.");

                if (dependencyAware)
                {
                    FocusedBoundaryTestEvidence.Stage(output, "versioned-source-receipt");
                    Assert.Equal(prior.InputVersion, reused.InputVersion);
                    Assert.NotEqual(pin, reused.InputVersion);
                    var sourceReceipt = RequireDependencyReceipt(finished, snapshot);
                    Assert.Null(sourceReceipt.PriorSnapshotId);
                    Assert.Null(sourceReceipt.PriorPathReceiptSha256);

                    FocusedBoundaryTestEvidence.Stage(output, "identical-capture-reuse");
                    Guid target = await UploadFixtureAsync(client, ct);
                    Assert.NotEqual(snapshot, target);
                    await WaitForAsync(replacement, async () => (int)(await ScalarAsync(observer, """
                        SELECT COUNT(*) FROM dbo.AzureInventorySnapshots
                        WHERE SnapshotId = @snapshot AND CaptureStatus = 1 AND ResourceCount > 0
                            AND WarningCount = 0 AND ErrorCount = 0 AND CompletenessScore = 1;
                        """, ct, target) ?? 0) == 1, "the identical target capture was not complete", ct);

                    var targetAdmission = DateTime.UtcNow;
                    await jobs.AdmitAsync(project, target, Subscription, false, pin, targetAdmission, targetAdmission.AddMinutes(4), ct);
                    await WaitForAsync(replacement, async () =>
                    {
                        string? outcome = (await jobs.TryGetAsync(project, target, ct))?.Outcome;
                        Assert.True(outcome is null or "succeeded", $"The target recorded non-success: {outcome}.");
                        return outcome == "succeeded";
                    }, "the replacement Worker did not finish the identical capture", ct);

                    FocusedBoundaryTestEvidence.Stage(output, "verified-path-lineage");
                    var targetKey = jobKey with { RunId = target };
                    var targetReceipt = RequireDependencyReceipt(
                        Assert.IsType<AnalysisRecoveryClaim>(await stages.ReadAsync(targetKey, ct)), target);
                    Assert.Equal(sourceReceipt.Evidence, targetReceipt.Evidence);
                    Assert.Equal(sourceReceipt.Configuration, targetReceipt.Configuration);
                    Assert.Equal<Guid?>(snapshot, targetReceipt.PriorSnapshotId);
                    Assert.Equal(AnalysisDependencyFingerprint.Digest(sourceReceipt), targetReceipt.PriorPathReceiptSha256);

                    Assert.Equal("succeeded", (await stages.ReadAsync(targetKey with { Stage = "securenow.carry_forward" }, ct))?.State);
                    Assert.Equal("succeeded", (await stages.ReadAsync(targetKey with { Stage = "securenow.drift" }, ct))?.State);
                    Assert.Null(await stages.ReadAsync(targetKey with { Stage = "securenow.privilege" }, ct));
                    Assert.Equal(finished.ResultReference, (await stages.ReadAsync(jobKey, ct))?.ResultReference);
                }
            }
            finally
            {
                await StopAsync(replacement);
                if (Volatile.Read(ref hostLeaseAcquired) != 0)
                    output.WriteLine("ARCHLUCID_SQL_WORKER_PROGRESS host-lease-acquired");
                if (await ObservedJobReclaimAsync(stages, jobKey, interrupted))
                    output.WriteLine("ARCHLUCID_SQL_WORKER_PROGRESS job-reclaimed");
                if (Volatile.Read(ref checkpointReused) != 0)
                    output.WriteLine("ARCHLUCID_SQL_WORKER_PROGRESS checkpoint-reused");
                if (!dependencyAware)
                    await ObserveNaturalLeaseAsync(interrupted, "after-stop");
            }
        }
        finally
        {
            await StopAsync(original);
        }

        async Task ObserveNaturalLeaseAsync(AnalysisRecoveryClaim interrupted, string phase)
        {
            // Run once outside each end of the replacement lifetime without changing the lease.
            // Use the Worker's bounded pending query, including its lease join and list position.
            using CancellationTokenSource diagnostic = new(TimeSpan.FromSeconds(2));
            bool observedLease = false;
            try
            {
                var claim = await stages.ReadAsync(jobKey, diagnostic.Token);
                if (claim is null)
                {
                    Report("lease-unavailable");
                    return;
                }
                if (claim.State != "running" || claim.Fence != interrupted.Fence || claim.Owner != interrupted.Owner)
                    return;
                if (claim.LeaseUntilUtc is not DateTime leaseUntil
                    || await ScalarAsync(observer, "SELECT SYSUTCDATETIME();", diagnostic.Token) is not DateTime sqlUtc)
                {
                    Report("lease-unavailable");
                    return;
                }

                Report(leaseUntil > sqlUtc ? "lease-active" : "lease-expired");
                observedLease = true;
                var pending = await jobs.ListPendingAsync(scope.TenantId, diagnostic.Token);
                bool listed = pending.Any(job => job.TenantId == scope.TenantId &&
                    job.WorkspaceId == scope.WorkspaceId && job.ProjectId == scope.ProjectId &&
                    job.SnapshotId == snapshot && job.InputVersion == pin);
                Report(listed ? "job-listed" : "job-not-listed");
            }
            catch (Exception ex) when (ex is SqlException or OperationCanceledException or InvalidOperationException or NotSupportedException)
            {
                // Missing evidence is not an empty pending list and must not replace the verdict.
                Report(observedLease ? "job-unavailable" : "lease-unavailable");
            }

            void Report(string classification) =>
                output.WriteLine($"ARCHLUCID_SQL_WORKER_PROGRESS natural-{classification}-{phase}");
        }
    }

    private static async Task<bool> ObservedJobReclaimAsync(SqlAnalysisRecoveryRepository stages,
        AnalysisRecoveryStageKey key, AnalysisRecoveryClaim interrupted)
    {
        // The counters survive terminal completion. Sample after stopping the replacement,
        // including on failure, without polling SQL while it competes for the leases.
        using CancellationTokenSource diagnostic = new(TimeSpan.FromSeconds(2));
        try
        {
            var observed = await stages.ReadAsync(key, diagnostic.Token);
            return observed is not null && observed.Fence > interrupted.Fence && observed.Attempts > interrupted.Attempts;
        }
        catch (Exception ex) when (ex is SqlException or OperationCanceledException or NotSupportedException)
        {
            // Unavailable diagnostic evidence does not replace the actual test result.
            return false;
        }
    }

    private static async Task<Guid> UploadFixtureAsync(HttpClient client, CancellationToken ct,
        bool? publicNetwork = null, bool grantReader = false)
    {
        using MemoryStream stream = new();
        stream.Write(AzureExtractorTestZipBuilder.BuildValidZip(includeManifest: true));
        stream.Position = 0;
        using (ZipArchive zip = new(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            JsonNode manifest;
            using (Stream contents = zip.GetEntry("manifest.json")!.Open())
                manifest = JsonNode.Parse(contents)!;
            manifest["collectionTimestamp"] = DateTimeOffset.UtcNow.ToString("O");
            Replace("manifest.json", manifest.ToJsonString());
            Replace("resources.json", JsonSerializer.Serialize(new[]
            {
                new
                {
                    resourceType = "Microsoft.Storage/storageAccounts",
                    resourceId = FixtureStorageId,
                    name = "rehearsal", location = "eastus", resourceGroup = "rehearsal",
                    properties = publicNetwork is { } enabled
                        ? new JsonObject { ["allowBlobPublicAccess"] = false, ["publicNetworkAccess"] = enabled ? "Enabled" : "Disabled" }
                        : new JsonObject { ["allowBlobPublicAccess"] = false },
                },
            }));
            if (grantReader)
                Replace("role-assignments.json", JsonSerializer.Serialize(new[]
                {
                    new { scope = FixtureStorageId, principalId = FixturePrincipalId, roleDefinitionId = FixtureReaderId },
                }));

            foreach (string companion in new[]
            {
                "federated-credentials.json", "entra-group-memberships.json", "application-owners.json",
                "directory-role-assignments.json", "graph-app-role-assignments.json",
                "adf-linked-services.json", "adf-datasets.json", "adf-pipeline-flows.json",
            })
                Replace(companion, "[]");

            void Replace(string file, string contents)
            {
                zip.GetEntry(file)?.Delete();
                using StreamWriter writer = new(zip.CreateEntry(file).Open());
                writer.Write(contents);
            }
        }

        using MultipartFormDataContent form = new();
        using ByteArrayContent zipContent = new(stream.ToArray());
        zipContent.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        form.Add(zipContent, "file", "worker-rehearsal.zip");
        using HttpResponseMessage response = await client.PostAsync("/v1/azure-extractor/upload", form, ct);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        using JsonDocument accepted = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return accepted.RootElement.GetProperty("snapshotId").GetGuid();
    }

    private static SqlConnectionStringBuilder RequireLoopback(string? value)
    {
        Assert.False(string.IsNullOrWhiteSpace(value), "Explicit disposable SQL configuration is required.");
        var config = new SqlConnectionStringBuilder(value);
        string[] endpoint = config.DataSource.Split(',');
        Assert.True(endpoint.Length == 2 && endpoint[0] == "127.0.0.1"
            && ushort.TryParse(endpoint[1], out ushort port) && port > 0
            && !config.IntegratedSecurity, "The rehearsal requires explicit loopback SQL authentication.");
        return config;
    }

    private static SecureNowDependencyReceipt RequireDependencyReceipt(AnalysisRecoveryClaim claim, Guid snapshot)
    {
        Assert.Equal("succeeded", claim.State);
        var receipt = Assert.IsType<SecureNowDependencyReceipt>(
            JsonSerializer.Deserialize<SecureNowDependencyReceipt>(Assert.IsType<string>(claim.ResultReference)));
        Assert.Equal(SecureNowDependencyReceipt.CurrentSchema, receipt.Schema);
        Assert.Equal(snapshot, receipt.SnapshotId);
        Assert.Matches("^[0-9A-F]{64}$", receipt.Evidence);
        Assert.Matches("^[0-9A-F]{64}$", receipt.Configuration);
        Assert.Matches("^[0-9A-F]{64}$", receipt.Paths);
        return receipt;
    }

    private static string WorkerSecureNowRecoveryPin(string workerDll, bool dependencyAware)
    {
        // Bind the admission to the actual Worker build, not the API test process's assembly.
        using PEReader pe = new(File.OpenRead(Path.Combine(Path.GetDirectoryName(workerDll)!, "ArchLucid.Application.dll")));
        MetadataReader metadata = pe.GetMetadataReader();
        Guid build = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
        string version = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"securenow-recovery-v1:{build:D}")));
        return dependencyAware ? AnalysisDependencyFingerprint.Digest(new { Version = version, Schema = 2 }) : version;
    }

    private static async Task InstallPauseAsync(SqlConnection sql, ScopeContext scope, Guid snapshot, CancellationToken ct)
    {
        Assert.Equal(0, Convert.ToInt32(await ScalarAsync(sql, $"""
            DECLARE @status int;
            EXEC @status = sys.sp_getapplock @Resource = N'{PauseName}',
                @LockMode = N'Exclusive', @LockOwner = N'Session', @LockTimeout = 0;
            SELECT @status;
            """, ct)));
        // Only the synthetic job in the unique test catalog can hit this pause.
        await ScalarAsync(sql, $"""
            CREATE TRIGGER dbo.ArchLucidFullWorkerRehearsalPause
                ON dbo.AnalysisStageRecovery AFTER INSERT, UPDATE AS
            BEGIN
                SET NOCOUNT ON;
                IF EXISTS (SELECT 1 FROM inserted
                    WHERE TenantId = '{scope.TenantId:D}' AND WorkspaceId = '{scope.WorkspaceId:D}'
                      AND ProjectId = '{scope.ProjectId:D}' AND RunId = '{snapshot:D}'
                      AND Pipeline = N'securenow' AND Stage = N'securenow.privilege' AND State = N'running')
                BEGIN
                    DECLARE @status int;
                    EXEC @status = sys.sp_getapplock @Resource = N'{PauseName}',
                        @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 25000;
                    IF @status < 0 THROW 51001, 'The rehearsal SQL pause expired', 1;
                END
            END;
            """, ct);
    }

    private static Task<object?> PriorUpdateAsync(SqlConnection sql, Guid snapshot, CancellationToken ct) =>
        ScalarAsync(sql, """
            SELECT UpdatedUtc FROM dbo.AnalysisStageRecovery
            WHERE RunId = @snapshot AND Pipeline = N'securenow' AND Stage = N'securenow.prior_snapshot';
            """, ct, snapshot);

    private static async Task<object?> ScalarAsync(SqlConnection sql, string text, CancellationToken ct, Guid? snapshot = null)
    {
        await using SqlCommand command = sql.CreateCommand();
        command.CommandText = text;
        command.CommandTimeout = 10;
        if (snapshot is { } value)
            command.Parameters.AddWithValue("@snapshot", value);
        return await command.ExecuteScalarAsync(ct);
    }

    private static Process StartWorker(string workerDll, string cs, Action<string>? observe = null, bool authority = false,
        bool dependencyAware = false, Guid? relationshipRemovalShadowSnapshot = null)
    {
        ProcessStartInfo start = new("dotnet")
        {
            UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(workerDll)!,
            RedirectStandardOutput = observe is not null,
        };
        start.ArgumentList.Add(workerDll);
        // Do not inherit any credentials, cloud endpoints, or host switches.
        start.Environment.Clear();
        foreach (string variable in new[] { "PATH", "DOTNET_ROOT", "DOTNET_ROOT_X64" })
        {
            if (Environment.GetEnvironmentVariable(variable) is { } value)
                start.Environment[variable] = value;
        }
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        start.Environment["Hosting__Role"] = "Worker";
        start.Environment["ArchLucid__StorageProvider"] = "Sql";
        start.Environment["ArchLucid__SqlTopology__Mode"] = "SingleCatalog";
        start.Environment["ConnectionStrings__ArchLucid"] = cs;
        start.Environment["ArchLucidAuth__Mode"] = "DevelopmentBypass";
        start.Environment["AgentExecution__Mode"] = "Simulator";
        start.Environment["Demo__Enabled"] = "false";
        start.Environment["Demo__SeedOnStartup"] = "false";
        start.Environment["Observability__ConsoleExporter__Enabled"] = "false";
        // This synthetic catalog is not exercising the independent tenant health recomputation job.
        start.Environment["ArchLucid__TenantHealthScoring__Enabled"] = "false";
        start.Environment["AnalysisExecution__EnableDurableSecureNowRecovery"] = authority ? "false" : "true";
        if (authority)
            start.Environment["AnalysisExecution__EnableDurableAuthorityRecovery"] = "true";
        start.Environment["AnalysisExecution__EnableDependencyAwareAnalysisReuse"] = dependencyAware ? "true" : "false";
        start.Environment["AnalysisExecution__EnableAnalyticalDependencyGraph"] = "false";
        if (relationshipRemovalShadowSnapshot is { } shadow)
        {
            start.Environment["ArchLucid__SecureNowArchitect__Neighborhood__RelationshipRemovalShadowSnapshotId"] = shadow.ToString("D");
            start.Environment["Logging__LogLevel__ArchLucid.Application.InfraEvidence.SecureNowRelationshipRemovalShadow"] = "Information";
        }
        start.Environment["HostLeaderElection__LeaseDurationSeconds"] = "15";
        start.Environment["HostLeaderElection__RenewIntervalSeconds"] = "5";
        Process worker = Process.Start(start) ?? throw new InvalidOperationException("Could not start ArchLucid.Worker.");
        if (observe is not null)
        {
            worker.OutputDataReceived += (_, args) =>
            {
                if (args.Data is { } line)
                {
                    observe(line);
                    Console.WriteLine(line);
                }
            };
            worker.BeginOutputReadLine();
        }
        return worker;
    }

    private static async Task WaitForAsync(Process? worker, Func<Task<bool>> probe, string failure, CancellationToken ct)
    {
        try
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                Assert.True(worker is null || !worker.HasExited, $"The actual Worker exited early: {failure}.");
                if (await probe())
                    return;
                await Task.Delay(200, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw new TimeoutException(failure);
        }
    }

    private static async Task StopAsync(Process worker)
    {
        if (!worker.HasExited)
            worker.Kill(entireProcessTree: true);
        else if (!worker.StartInfo.RedirectStandardOutput)
            return;
        using CancellationTokenSource stop = new(TimeSpan.FromSeconds(5));
        // Also drain any redirected events from a replacement that already exited.
        await worker.WaitForExitAsync(stop.Token);
    }

    private sealed class FixtureScopeProvider(ScopeContext scope) : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => scope;
    }

    private sealed class AuthorityAdmissionOnlyFactory() : ArchLucidApiFactory(sqlAuthorityStorage: true)
    {
        protected override IReadOnlyDictionary<string, string?> GetAdditionalHostConfigurationOverrides() =>
            new Dictionary<string, string?>
            {
                ["AnalysisExecution:EnableDurableAuthorityRecovery"] = "true",
                ["FeatureManagement:FeatureFlags:AsyncAuthorityPipeline"] = "true",
                ["FeatureManagement:AsyncAuthorityPipeline"] = "true",
            };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                foreach (var registered in services.Where(service => service.ImplementationType == typeof(AuthorityPipelineWorkHostedService)).ToArray())
                    services.Remove(registered);
            });
        }
    }

    private sealed class CaptureOnlyFactory() : ArchLucidApiFactory(sqlAuthorityStorage: true)
    {
        protected override void ApplySqlCatalogCustomSettings(Dictionary<string, string?> settings)
        {
            base.ApplySqlCatalogCustomSettings(settings);
            settings["AnalysisExecution:EnableDurableSecureNowRecovery"] = "false";
            settings["ArchLucid:TenantHealthScoring:Enabled"] = "false";
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAzureInventorySnapshotPostMaterializeCoordinator>();
                services.AddSingleton<IAzureInventorySnapshotPostMaterializeCoordinator>(new SeedWithoutAnalysis());
            });
        }
    }

    private sealed class SeedWithoutAnalysis : IAzureInventorySnapshotPostMaterializeCoordinator
    {
        public Task OnSnapshotMaterializedAsync(
            ScopeContext scope, Guid snapshotId, string? subscriptionId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
