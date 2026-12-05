using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecureNowRecoverySessionTests
{
    [Fact]
    public async Task Job_restart_cannot_publish_success_from_another_input_version()
    {
        SecureNowAnalysisRecoveryJob job = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
            SnapshotId = Guid.NewGuid(), InputVersion = new string('A', 64)
        };
        var key = new AnalysisRecoveryStageKey(SecureNowRecoverySession.Scope(job), "securenow", job.SnapshotId, "job");
        Mock<IAnalysisRecoveryRepository> stages = new(MockBehavior.Strict);
        stages.Setup(repo => repo.ReadAsync(key, CancellationToken.None)).ReturnsAsync(new AnalysisRecoveryClaim
        {
            State = "succeeded", InputVersion = new string('B', 64), ResultReference = job.SnapshotId.ToString("D")
        });
        Mock<ISecureNowAnalysisRecoveryJobs> jobs = new(MockBehavior.Strict);
        jobs.Setup(repo => repo.TryGetAsync(key.Scope, job.SnapshotId, CancellationToken.None)).ReturnsAsync(job);
        Mock<IOptionsMonitor<AnalysisStageExecutionOptions>> options = new(MockBehavior.Strict);
        var restarted = new SecureNowAnalysisDurableRecovery(jobs.Object, stages.Object, options.Object,
            new FakeTimeProvider(), NullLogger<SecureNowAnalysisDurableRecovery>.Instance);

        await Assert.ThrowsAsync<ConflictException>(() => restarted.ExecuteAsync(job,
            (_, _) => throw new InvalidOperationException("A version mismatch must not replay work."), CancellationToken.None));
        jobs.VerifyAll();
        stages.VerifyAll();
    }

    [Theory]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("missing")]
    [InlineData("deadline")]
    public async Task Recovered_delivery_must_bind_to_its_scoped_admission_before_checkpoint_or_evidence_reads(string mismatch)
    {
        SecureNowAnalysisRecoveryJob delivery = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
            SnapshotId = Guid.NewGuid(), InputVersion = new string('A', 64), Outcome = AnalysisStageOutcome.Succeeded,
        };
        SecureNowAnalysisRecoveryJob? stored = mismatch == "missing" ? null : new()
        {
            TenantId = delivery.TenantId,
            WorkspaceId = mismatch == "workspace" ? Guid.NewGuid() : delivery.WorkspaceId,
            ProjectId = mismatch == "project" ? Guid.NewGuid() : delivery.ProjectId,
            SnapshotId = delivery.SnapshotId,
            InputVersion = delivery.InputVersion,
            DeadlineUtc = mismatch == "deadline" ? DateTime.UnixEpoch : delivery.DeadlineUtc,
            Outcome = AnalysisStageOutcome.Succeeded,
        };
        ProjectScopeKey project = SecureNowRecoverySession.Scope(delivery);
        Mock<ISecureNowAnalysisRecoveryJobs> jobs = new(MockBehavior.Strict);
        jobs.Setup(repo => repo.TryGetAsync(project, delivery.SnapshotId, CancellationToken.None)).ReturnsAsync(stored);
        Mock<IAnalysisRecoveryRepository> stages = new(MockBehavior.Strict);
        var restarted = new SecureNowAnalysisDurableRecovery(jobs.Object, stages.Object,
            Mock.Of<IOptionsMonitor<AnalysisStageExecutionOptions>>(), new FakeTimeProvider(),
            NullLogger<SecureNowAnalysisDurableRecovery>.Instance);

        await Assert.ThrowsAsync<ConflictException>(() => restarted.ExecuteAsync(delivery,
            (_, _) => throw new InvalidOperationException("Unbound recovery may not read evidence."), CancellationToken.None));

        jobs.Verify(repo => repo.TryGetAsync(project, delivery.SnapshotId, CancellationToken.None), Times.Once);
        stages.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sql_recovery_denies_another_project_or_workspace_before_opening_a_catalog(bool otherWorkspace)
    {
        ScopeContext active = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        SecureNowAnalysisRecoveryJob delivery = new()
        {
            TenantId = active.TenantId, WorkspaceId = otherWorkspace ? Guid.NewGuid() : active.WorkspaceId,
            ProjectId = otherWorkspace ? active.ProjectId : Guid.NewGuid(), SnapshotId = Guid.NewGuid(),
        };
        var factory = new Mock<ISqlConnectionFactory>(MockBehavior.Strict);
        var stages = new Mock<IAnalysisRecoveryRepository>(MockBehavior.Strict);
        var jobs = new SqlSecureNowAnalysisRecoveryJobs(factory.Object,
            Mock.Of<IScopeContextProvider>(provider => provider.GetCurrentScope() == active));
        var restarted = new SecureNowAnalysisDurableRecovery(jobs, stages.Object,
            Mock.Of<IOptionsMonitor<AnalysisStageExecutionOptions>>(), new FakeTimeProvider(),
            NullLogger<SecureNowAnalysisDurableRecovery>.Instance);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => restarted.ExecuteAsync(delivery,
            (_, _) => throw new InvalidOperationException("Wrong-scope recovery may not read evidence."), CancellationToken.None));

        Assert.Equal("SecureNow recovery requires the active project scope.", error.Message);
        factory.VerifyNoOtherCalls();
        stages.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Reclaim_uses_completed_stage_without_reinvoking_work()
    {
        Guid target = Guid.NewGuid();
        Guid prior = Guid.NewGuid();
        SecureNowAnalysisRecoveryJob job = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
            SnapshotId = target, InputVersion = new string('A', 64)
        };
        Mock<IAnalysisRecoveryRepository> store = new(MockBehavior.Strict);
        const string stage = "securenow.prior_snapshot";
        AnalysisRecoveryStageKey key = new(SecureNowRecoverySession.Scope(job), "securenow", target, stage);
        store.Setup(repo => repo.ClaimAsync(key, job.InputVersion, It.IsAny<Guid>(), 30, 3, CancellationToken.None))
            .ReturnsAsync(new AnalysisRecoveryClaim
            {
                State = "succeeded", InputVersion = job.InputVersion, ResultReference = $"\"{prior:D}\"",
                Fence = 1, Attempts = 1
            });
        SecureNowRecoverySession session = new(store.Object, job, 3, new FakeTimeProvider(),
            NullLogger.Instance, CancellationToken.None);

        Guid? result = await session.ExecuteAsync<Guid?>(stage,
            _ => throw new InvalidOperationException("Completed work must not be invoked."), null, CancellationToken.None);

        Assert.Equal(prior, result);
        store.VerifyAll();
    }

    [Theory]
    [InlineData("current", false, false, true)]
    [InlineData("current", true, true, true)]
    [InlineData("current", null, true, true)]
    [InlineData("stale", false, true, false)]
    [InlineData("missing", false, true, false)]
    public async Task Recovered_drift_coverage_only_trusts_digests_from_the_current_build(
        string build, bool? reportedIncomplete, bool expectedIncomplete, bool retainsDigest)
    {
        SecureNowAnalysisRecoveryJob job = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
            SnapshotId = Guid.NewGuid(), InputVersion = new string('A', 64)
        };
        Mock<IAnalysisRecoveryRepository> store = new(MockBehavior.Strict);
        const string stage = "securenow.drift";
        SecureNowRecoverySession session = new(store.Object, job, 3, new FakeTimeProvider(),
            NullLogger.Instance, CancellationToken.None, versioned: true);
        var key = new AnalysisRecoveryStageKey(SecureNowRecoverySession.Scope(job), "securenow", job.SnapshotId, stage);
        string version = session.VersionFor(stage);
        string digest = new('B', 64);
        AnalysisRecoveryClaim claim = new()
        {
            State = "succeeded", InputVersion = version, Fence = 1, Attempts = 1,
            ResultReference = JsonSerializer.Serialize(new PrivilegePathEngineResult
            {
                Succeeded = true,
                ResourceAnalysisCoverageIncomplete = reportedIncomplete,
                ResourceAnalysisCoverageModuleBuildId = build switch
                {
                    "current" => FourRealityDriftResourceCoverage.ModuleBuildId,
                    "stale" => Guid.Empty,
                    _ => null
                },
                ResourceAnalysisCoverageDigest = digest
            }, AuditJsonSerializationOptions.Instance)
        };
        store.Setup(repo => repo.ReadAsync(key, CancellationToken.None)).ReturnsAsync(claim);
        store.Setup(repo => repo.ClaimAsync(key, version, It.IsAny<Guid>(), 30, 3, CancellationToken.None))
            .ReturnsAsync(claim);

        await session.ExecuteAsync<PrivilegePathEngineResult>(stage,
            _ => throw new InvalidOperationException("Completed work must not be invoked."), null, CancellationToken.None);

        Assert.Equal(expectedIncomplete, session.ResourceAnalysisCoverageIncomplete);
        Assert.Equal(retainsDigest ? digest : null, session.ResourceAnalysisCoverageDigest);
        store.VerifyAll();
    }

    [Fact]
    public async Task Ambiguous_audit_side_effect_is_never_replayed()
    {
        SecureNowAnalysisRecoveryJob job = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
            SnapshotId = Guid.NewGuid(), InputVersion = new string('A', 64)
        };
        Mock<IAnalysisRecoveryRepository> store = new(MockBehavior.Strict);
        const string stage = "securenow.audit_readiness";
        AnalysisRecoveryStageKey key = new(SecureNowRecoverySession.Scope(job), "securenow", job.SnapshotId, stage);
        store.Setup(repo => repo.ClaimAsync(key, job.InputVersion, It.IsAny<Guid>(), 30, 1, CancellationToken.None))
            .ReturnsAsync(new AnalysisRecoveryClaim
            {
                State = "failed", InputVersion = job.InputVersion, Fence = 2, Attempts = 1
            });
        SecureNowRecoverySession session = new(store.Object, job, 3, new FakeTimeProvider(),
            NullLogger.Instance, CancellationToken.None);

        AnalysisStageExecutionException failure = await Assert.ThrowsAsync<AnalysisStageExecutionException>(() =>
            session.ExecuteAsync<bool>(stage, _ => throw new InvalidOperationException("Audit cannot replay."),
                null, CancellationToken.None));

        Assert.Equal(AnalysisStageOutcome.RetryExhausted, failure.Outcome);
        store.VerifyAll();
    }
}
