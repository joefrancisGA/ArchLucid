using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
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
public sealed class SecureNowFullWorkerRestartSqlIntegrationTests(ITestOutputHelper output)
{
    private const string WorkerPathVariable = "ARCHLUCID_FULL_WORKER_REHEARSAL_DLL";
    private const string WorkerSqlName = "ArchLucid.FullWorkerRestartRehearsal";
    private const string PauseName = "ArchLucid.FullWorkerRestart.AfterPriorSnapshot";
    private const string CatalogPrefix = "ArchLucidTest_";
    private const string Subscription = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";

    [SkippableFact]
    public async Task Actual_worker_restarts_from_a_durable_secure_now_checkpoint()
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
        string pin = WorkerLegacyRecoveryPin(workerDll);
        var admitted = await jobs.AdmitAsync(project, snapshot, Subscription, true, pin,
            admittedAt, admittedAt.AddMinutes(4), ct);

        FocusedBoundaryTestEvidence.Stage(output, "first-worker-checkpoint");
        using Process original = StartWorker(workerDll, cs);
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
            });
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
                Assert.Equal(snapshot.ToString("D"), finished.ResultReference);
                Assert.False(await stages.CompleteAsync(jobKey, interrupted.Owner!.Value, interrupted.Fence, "stale", null, ct));
                output.WriteLine("A different Worker retained the checkpoint and original admission, and fenced the old owner.");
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
            }
        }
        finally
        {
            await StopAsync(original);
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

    private static async Task<Guid> UploadFixtureAsync(HttpClient client, CancellationToken ct)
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
                    resourceId = $"/subscriptions/{Subscription}/resourceGroups/rehearsal/providers/Microsoft.Storage/storageAccounts/rehearsal",
                    name = "rehearsal", location = "eastus", resourceGroup = "rehearsal",
                    properties = new { allowBlobPublicAccess = false },
                },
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

    private static string WorkerLegacyRecoveryPin(string workerDll)
    {
        // Admit legacy durable work with the version of the actual Worker build,
        // not the API test process's application assembly or a fabricated checkpoint.
        using PEReader pe = new(File.OpenRead(Path.Combine(Path.GetDirectoryName(workerDll)!, "ArchLucid.Application.dll")));
        MetadataReader metadata = pe.GetMetadataReader();
        Guid build = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"securenow-recovery-v1:{build:D}")));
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

    private static Process StartWorker(string workerDll, string cs, Action<string>? observe = null)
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
        start.Environment["AnalysisExecution__EnableDurableSecureNowRecovery"] = "true";
        start.Environment["AnalysisExecution__EnableDependencyAwareAnalysisReuse"] = "false";
        start.Environment["AnalysisExecution__EnableAnalyticalDependencyGraph"] = "false";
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
