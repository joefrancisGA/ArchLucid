using System.Diagnostics;
using System.Reflection;

using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Data.SqlClient;

await RestartRehearsal.RunAsync(args, TimeProvider.System);

internal sealed class RestartRehearsal
{
    private const string Version = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
    private const string OtherVersion = "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";
    private const int LeaseSeconds = 15;
    private const string StageReference = "fixture:committed-recovery-stage";

    internal static async Task RunAsync(string[] args, TimeProvider clock)
    {
        string cs = GetDisposableConnection();
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(90));
        CancellationToken ct = budget.Token;
        if (args.Length == 0)
        {
            ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
            Guid run = Guid.NewGuid(), firstOwner = Guid.NewGuid();
            using Process first = StartChild("first", scope, run, firstOwner);
            try
            {
                string? ready = await first.StandardOutput.ReadLineAsync(ct);
                Require(ready == "checkpoint-written", "The original child did not persist the checkpoint.");
            }
            finally
            {
                if (!first.HasExited)
                    first.Kill(entireProcessTree: true);
                await first.WaitForExitAsync(ct);
            }
            Require(first.ExitCode != 0, "The first child exited normally before the forced stop.");

            using Process replacement = StartChild("replacement", scope, run, firstOwner);
            try
            {
                string result = await replacement.StandardOutput.ReadToEndAsync(ct);
                await replacement.WaitForExitAsync(ct);
                Require(replacement.ExitCode == 0 && result.Trim() == "checkpoint-reused-and-job-completed",
                    "The replacement child did not reuse the checkpoint and complete the original job.");
            }
            finally
            {
                if (!replacement.HasExited)
                    replacement.Kill(entireProcessTree: true);
            }
            Console.WriteLine("Passed: hard stop, lease expiry, persisted checkpoint reuse, stale fenced write denial, and idempotent redelivery.");
            return;
        }

        Require(args.Length == 6 && args[0] is "first" or "replacement", "Invalid rehearsal mode.");
        ScopeContext childScope = new()
        {
            TenantId = Guid.Parse(args[1]), WorkspaceId = Guid.Parse(args[2]), ProjectId = Guid.Parse(args[3]),
        };
        Guid snapshot = Guid.Parse(args[4]), previousOwner = Guid.Parse(args[5]);
        ProjectScopeKey project = ProjectScopeKey.From(childScope);
        var job = new AnalysisRecoveryStageKey(project, "securenow", snapshot, "job");
        var stage = job with { Stage = "securenow.prior_snapshot" };
        SqlConnectionFactory db = new(cs);
        ScopeProvider provider = new(childScope);
        SqlSecureNowAnalysisRecoveryJobs admissions = new(db, provider);
        SqlAnalysisRecoveryRepository stages = new(db, provider);

        if (args[0] == "first")
        {
            DateTime now = clock.GetUtcNow().UtcDateTime;
            var admitted = await admissions.AdmitAsync(project, snapshot, "fixture", false, Version, now, now.AddMinutes(5), ct);
            var claimedJob = await stages.ClaimAsync(job, Version, previousOwner, LeaseSeconds, 3, ct);
            var claimedStage = await stages.ClaimAsync(stage, Version, previousOwner, LeaseSeconds, 3, ct);
            Require(admitted.Outcome is null && claimedJob.Owner == previousOwner && claimedJob.Fence == 1,
                "The original child did not own a fresh job.");
            Require(await stages.CompleteAsync(stage, previousOwner, claimedStage.Fence, StageReference, null, ct),
                "The original child did not commit its stage.");
            Console.WriteLine("checkpoint-written");
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return;
        }

        var priorJob = await admissions.TryGetAsync(project, snapshot, ct) ?? throw new InvalidOperationException("Missing durable admission.");
        var priorStage = await stages.ReadAsync(stage, ct) ?? throw new InvalidOperationException("Missing durable stage.");
        Require(priorJob.Outcome is null && priorStage.State == "succeeded" && priorStage.ResultReference == StageReference,
            "A partial job claimed success or lost its completed stage.");
        await admissions.RecordOutcomeAsync(priorJob, "succeeded", ct);
        Require((await admissions.TryGetAsync(project, snapshot, ct))?.Outcome is null,
            "A completed stage must not publish premature job success.");
        DateTime redeliveryTime = clock.GetUtcNow().UtcDateTime;
        var duplicate = await admissions.AdmitAsync(project, snapshot, "other", true, OtherVersion,
            redeliveryTime, redeliveryTime.AddHours(1), ct);
        Require(duplicate.InputVersion == Version && duplicate.DeadlineUtc == priorJob.DeadlineUtc && !duplicate.FullRecompute,
            "Redelivery replaced the original analysis inputs or deadline.");
        Guid replacementOwner = Guid.NewGuid();
        AnalysisRecoveryClaim claim;
        do
        {
            claim = await stages.ClaimAsync(job, Version, replacementOwner, LeaseSeconds, 3, ct);
            if (claim.Owner != replacementOwner)
                await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
        }
        while (claim.Owner != replacementOwner);

        var reused = await stages.ClaimAsync(stage, Version, replacementOwner, LeaseSeconds, 3, ct);
        Require(claim.Fence == 2 && reused.State == "succeeded" && reused.ResultReference == StageReference
            && reused.Fence == priorStage.Fence && reused.Attempts == 1,
            "Replacement repeated completed work or failed to advance the job fence.");
        Require(!await stages.CompleteAsync(job, previousOwner, 1, "stale", null, ct), "A killed owner could publish a stale result.");
        Require(await stages.CompleteAsync(job, replacementOwner, claim.Fence, snapshot.ToString("D"), null, ct),
            "The replacement did not commit the terminal checkpoint.");
        await admissions.RecordOutcomeAsync(duplicate, "succeeded", ct);
        DateTime replayTime = clock.GetUtcNow().UtcDateTime;
        var replay = await admissions.AdmitAsync(project, snapshot, "fixture", false, Version,
            replayTime, replayTime.AddMinutes(5), ct);
        Require(replay.Outcome == "succeeded" && replay.DeadlineUtc == priorJob.DeadlineUtc,
            "Redelivery after completion did not preserve the one terminal result.");
        Console.WriteLine("checkpoint-reused-and-job-completed");
    }

    private static string GetDisposableConnection()
    {
        var config = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ARCHLUCID_RESTART_REHEARSAL_SQL"));
        const string prefix = "ArchLucidRestartRehearsal";
        string source = config.DataSource;
        string[] endpoint = (source.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase) ? source[4..] : source).Split(',');
        Require(endpoint.Length == 2 && endpoint[0] == "127.0.0.1"
            && ushort.TryParse(endpoint[1], out ushort port) && port > 0
            && config.InitialCatalog.StartsWith(prefix, StringComparison.Ordinal)
            && Guid.TryParseExact(config.InitialCatalog[prefix.Length..], "N", out _)
            && !config.IntegratedSecurity, "This fixture requires an explicitly named, disposable loopback SQL catalog.");
        return config.ConnectionString;
    }

    private static Process StartChild(string mode, ScopeContext scope, Guid snapshot, Guid owner)
    {
        string host = Environment.ProcessPath ?? throw new InvalidOperationException("Runtime host unavailable.");
        ProcessStartInfo start = new(host) { RedirectStandardOutput = true, UseShellExecute = false };
        if (Path.GetFileNameWithoutExtension(host).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        foreach (string argument in new[] { mode, scope.TenantId.ToString("D"), scope.WorkspaceId.ToString("D"),
            scope.ProjectId.ToString("D"), snapshot.ToString("D"), owner.ToString("D") })
            start.ArgumentList.Add(argument);
        return Process.Start(start) ?? throw new InvalidOperationException("Could not start the rehearsal child.");
    }

    private static void Require(bool condition, string invariant)
    {
        if (!condition)
            throw new InvalidOperationException(invariant);
    }

    private sealed class ScopeProvider(ScopeContext scope) : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => scope;
    }
}
