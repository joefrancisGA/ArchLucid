namespace ArchLucid.Retrieval.FineTuning.Consent;

internal readonly record struct SharedTrainingHandoffKey(Guid TenantId, Guid JobId, long ConsentEpoch);

internal enum SharedTrainingProviderDisposition
{
    Accepted,
    VerifiedNoRetainedCopies,
}

/// <summary>
/// In-process reference for the proposed shared-training consent boundary. It does not activate export,
/// send data, or replace the required durable multi-worker fence. Provider acknowledgments are assumed
/// authenticated and bound to the specific handoff before they are passed here.
/// </summary>
internal sealed class SharedTrainingWithdrawalHandoff
{
    private readonly object _sync = new();
    private readonly SharedTrainingHandoffKey _key;
    private bool _withdrawn;
    private bool _handoffStarted;
    private bool _localCopiesErased;
    private bool _providerErasureVerified;

    public SharedTrainingWithdrawalHandoff(SharedTrainingHandoffKey key)
    {
        if (key.TenantId == Guid.Empty || key.JobId == Guid.Empty || key.ConsentEpoch <= 0)
            throw new ArgumentException("A scoped job and consent epoch are required.", nameof(key));
        _key = key;
    }

    // This callback initiates the attempt only. It must not wait on asynchronous provider completion.
    public bool TryStartProviderHandoff(SharedTrainingHandoffKey workerKey, Action<SharedTrainingHandoffKey> beginAttempt)
    {
        ArgumentNullException.ThrowIfNull(beginAttempt);

        SharedTrainingHandoffKey attemptKey;
        lock (_sync)
        {
            if (_withdrawn || _handoffStarted || workerKey != _key)
                return false;

            // Reserve before invoking the callback. A lost acknowledgment (including an exception in the callback)
            // must leave this epoch non-retryable and the provider copy status unknown.
            _handoffStarted = true;
            attemptKey = _key;
        }

        // Invoke external code outside the lock to avoid blocking/deadlocking other operations on this handoff.
        beginAttempt(attemptKey);
        return true;
    }

    public void Withdraw()
    {
        lock (_sync)
        {
            _withdrawn = true;
        }
    }

    public bool RecordLocalErasure()
    {
        lock (_sync)
        {
            if (!_withdrawn)
                return false;

            _localCopiesErased = true;
            return true;
        }
    }

    public bool RecordProviderDisposition(SharedTrainingHandoffKey receiptKey, SharedTrainingProviderDisposition disposition)
    {
        lock (_sync)
        {
            if (receiptKey != _key || !_handoffStarted)
                return false;

            if (disposition == SharedTrainingProviderDisposition.Accepted)
                return true;

            if (disposition != SharedTrainingProviderDisposition.VerifiedNoRetainedCopies || !_withdrawn)
                return false;

            _providerErasureVerified = true;
            return true;
        }
    }

    public bool CanReportErasureComplete()
    {
        lock (_sync)
        {
            return _withdrawn && _localCopiesErased && (!_handoffStarted || _providerErasureVerified);
        }
    }
}
