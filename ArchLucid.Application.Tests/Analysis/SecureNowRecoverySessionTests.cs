using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.Configuration;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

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
        Mock<IOptionsMonitor<AnalysisStageExecutionOptions>> options = new(MockBehavior.Strict);
        var restarted = new SecureNowAnalysisDurableRecovery(jobs.Object, stages.Object, options.Object,
            new FakeTimeProvider(), NullLogger<SecureNowAnalysisDurableRecovery>.Instance);

        await Assert.ThrowsAsync<ConflictException>(() => restarted.ExecuteAsync(job,
            (_, _) => throw new InvalidOperationException("A version mismatch must not replay work."), CancellationToken.None));
        jobs.VerifyNoOtherCalls();
        stages.VerifyAll();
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
