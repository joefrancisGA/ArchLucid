using ArchLucid.Retrieval.FineTuning.Consent;

namespace ArchLucid.Retrieval.Tests.FineTuning;

[Trait("Category", "Unit")]
public sealed class SharedTrainingWithdrawalHandoffTests
{
    [Fact]
    public async Task Withdrawal_winning_after_worker_read_epoch_but_before_handoff_prevents_provider_use()
    {
        SharedTrainingHandoffKey stagedJob = Key();
        var handoff = new SharedTrainingWithdrawalHandoff(stagedJob);
        var provider = new FakeProvider();

        var workerReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseWorker = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<bool> worker = Task.Run(async () =>
        {
            workerReady.SetResult();
            await releaseWorker.Task;
            return handoff.TryStartProviderHandoff(stagedJob, provider.Begin);
        });
        await workerReady.Task.WaitAsync(TimeSpan.FromSeconds(5));
        handoff.Withdraw();
        releaseWorker.SetResult();

        Assert.False(await worker.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(handoff.TryStartProviderHandoff(stagedJob with { ConsentEpoch = stagedJob.ConsentEpoch + 1 }, provider.Begin));
        Assert.Equal(0, provider.Attempts);
        Assert.False(handoff.CanReportErasureComplete());
        Assert.True(handoff.RecordLocalErasure());
        Assert.True(handoff.CanReportErasureComplete());
    }

    [Fact]
    public void Lost_provider_acknowledgment_fences_retry_and_keeps_erasure_incomplete()
    {
        SharedTrainingHandoffKey job = Key();
        var handoff = new SharedTrainingWithdrawalHandoff(job);
        var provider = new FakeProvider(loseAcknowledgment: true);

        Assert.Throws<TimeoutException>(() => handoff.TryStartProviderHandoff(job, provider.Begin));
        Assert.False(handoff.TryStartProviderHandoff(job, provider.Begin));
        handoff.Withdraw();
        Assert.True(handoff.RecordLocalErasure());

        Assert.Equal(1, provider.Attempts);
        Assert.False(handoff.TryStartProviderHandoff(job, provider.Begin));
        Assert.False(handoff.CanReportErasureComplete());
        Assert.True(handoff.RecordProviderDisposition(job, SharedTrainingProviderDisposition.Accepted));
        Assert.False(handoff.CanReportErasureComplete());
        Assert.False(handoff.RecordProviderDisposition(
            job with { ConsentEpoch = job.ConsentEpoch + 1 }, SharedTrainingProviderDisposition.VerifiedNoRetainedCopies));
        Assert.False(handoff.RecordProviderDisposition(
            job with { TenantId = Guid.NewGuid() }, SharedTrainingProviderDisposition.VerifiedNoRetainedCopies));
        Assert.False(handoff.CanReportErasureComplete());
        Assert.True(handoff.RecordProviderDisposition(job, SharedTrainingProviderDisposition.VerifiedNoRetainedCopies));
        Assert.True(handoff.CanReportErasureComplete());
    }

    [Fact]
    public void Verified_provider_erasure_does_not_substitute_for_local_erasure()
    {
        SharedTrainingHandoffKey job = Key();
        var handoff = new SharedTrainingWithdrawalHandoff(job);
        var provider = new FakeProvider();
        Assert.True(handoff.TryStartProviderHandoff(job, provider.Begin));
        handoff.Withdraw();

        Assert.True(handoff.RecordProviderDisposition(job, SharedTrainingProviderDisposition.VerifiedNoRetainedCopies));
        Assert.False(handoff.CanReportErasureComplete());
        Assert.True(handoff.RecordLocalErasure());
        Assert.True(handoff.CanReportErasureComplete());
    }

    [Fact]
    public void Next_batch_rechecks_queued_jobs_and_keeps_withdrawn_job_excluded_across_consent_epoch_changes()
    {
        var withdrawnJob = Key();
        var eligibleJob = Key();
        var withdrawn = new SharedTrainingWithdrawalHandoff(withdrawnJob);
        var eligible = new SharedTrainingWithdrawalHandoff(eligibleJob);
        var queued = new[] { (withdrawnJob, withdrawn), (eligibleJob, eligible) };
        var nextBatch = new List<SharedTrainingHandoffKey>();

        withdrawn.Withdraw();
        foreach (var (job, fence) in queued)
            fence.TryStartProviderHandoff(job, nextBatch.Add);

        Assert.Equal(eligibleJob, Assert.Single(nextBatch));
        Assert.False(withdrawn.TryStartProviderHandoff(withdrawnJob with { ConsentEpoch = withdrawnJob.ConsentEpoch + 1 },
            nextBatch.Add));
        Assert.False(eligible.TryStartProviderHandoff(eligibleJob, nextBatch.Add));
        Assert.Single(nextBatch);
        Assert.False(withdrawn.CanReportErasureComplete());
        Assert.True(withdrawn.RecordLocalErasure());
        Assert.True(withdrawn.CanReportErasureComplete());
    }

    private static SharedTrainingHandoffKey Key() => new(Guid.NewGuid(), Guid.NewGuid(), ConsentEpoch: 7);

    private sealed class FakeProvider(bool loseAcknowledgment = false)
    {
        internal int Attempts { get; private set; }

        internal void Begin(SharedTrainingHandoffKey key)
        {
            Assert.NotEqual(Guid.Empty, key.JobId);
            Attempts++;
            if (loseAcknowledgment)
                throw new TimeoutException("Synthetic provider accepted or lost the request without an acknowledgment.");
        }
    }
}
