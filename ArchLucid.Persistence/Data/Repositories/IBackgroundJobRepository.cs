namespace ArchLucid.Persistence.Data.Repositories;

public interface IBackgroundJobRepository
{
    Task InsertAsync(BackgroundJobRow row, CancellationToken cancellationToken = default);

    /// <summary>Atomically inserts a pending row when non-terminal count is below <paramref name="maxPendingJobs" />.</summary>
    Task<bool> TryInsertPendingJobIfUnderCapacityAsync(
        BackgroundJobRow row,
        int maxPendingJobs,
        CancellationToken cancellationToken = default);

    Task<BackgroundJobRow?> GetAsync(string jobId, CancellationToken cancellationToken = default);

    /// <summary>Sets state to Running when currently Pending. Returns rows affected (1 if claimed).</summary>
    Task<int> TryMarkRunningAsync(string jobId, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Under <c>READ COMMITTED</c> + <c>UPDLOCK, ROWLOCK</c>, reads the job row and either deletes the queue message
    ///     logically
    ///     (unknown/terminal/running duplicate), claims <c>Pending</c> by moving to <c>Running</c>, or leaves the message for
    ///     retry.
    /// </summary>
    Task<QueuedBackgroundJobPrepareResult> TryPrepareQueuedJobAsync(
        string jobId,
        CancellationToken cancellationToken = default);

    /// <summary>Publishes the result only while this job attempt still owns the running row.</summary>
    /// <returns>True if the result was published. False if the job or attempt no longer owns the row.</returns>
    Task<bool> MarkSucceededAsync(
        string jobId,
        int expectedRetryCount,
        string resultBlobName,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);

    /// <summary>Fails only the running attempt whose retry count immediately precedes <paramref name="retryCount"/>.</summary>
    Task MarkFailedTerminalAsync(
        string jobId,
        string error,
        int retryCount,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Marks a job <c>Failed</c> when queue notification fails after insert or stale reclaim moved the row to
    ///     <c>Pending</c>. Processor terminal paths use <see cref="MarkFailedTerminalAsync" /> (running workers only).
    /// </summary>
    Task MarkFailedTerminalFromQueuedStateAsync(
        string jobId,
        string error,
        int retryCount,
        CancellationToken cancellationToken = default);

    /// <summary>Requeues only the running attempt whose retry count immediately precedes <paramref name="retryCount"/>.</summary>
    /// <returns><see langword="true" /> when the matching attempt moved to <c>Pending</c>; otherwise <see langword="false" />.</returns>
    Task<bool> MarkPendingRetryAsync(
        string jobId,
        int retryCount,
        string error,
        CancellationToken cancellationToken = default);

    Task MarkCanceledAsync(string jobId, CancellationToken cancellationToken = default);

    Task<int> CountNonTerminalAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Reclaims stale <see cref="BackgroundJobRow.State"/> = <c>Running</c> rows missed when a worker vanished.
    ///     Moves eligible rows to <c>Pending</c> (increments retries, clears <see cref="BackgroundJobRow.StartedUtc"/>)
    ///     and marks exhausted rows <c>Failed</c>. Returns job ids moved to <c>Pending</c> for queue re-notification.
    /// </summary>
    Task<IReadOnlyList<string>> ResetStaleRunningJobsOlderThanAsync(
        TimeSpan maxRunningAge,
        CancellationToken cancellationToken = default);
}
