using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

/// <summary>
///     Process-local checkpoints for StorageProvider=InMemory. SQL remains the durable fenced store.
///     Predecessor observation needs Runs/GraphSnapshots joins, so it stays empty here.
/// </summary>
public sealed class InMemoryAnalysisRecoveryRepository(IScopeContextProvider scopeProvider) : IAnalysisRecoveryRepository
{
    private readonly object _gate = new();
    private readonly Dictionary<StageId, StoredStage> _stages = [];

    public Task<AnalysisRecoveryClaim?> ReadAsync(AnalysisRecoveryStageKey key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DemandScope(key);

        lock (_gate)
        {
            return Task.FromResult(_stages.TryGetValue(Id(key), out StoredStage? stored) ? stored.ToClaim() : null);
        }
    }

    public Task<AuthorityGraphCheckpointPredecessor?> ReadImmediateAuthorityGraphPredecessorAsync(
        ProjectScopeKey scope, Guid runId, long activeFence, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DemandScope(new AnalysisRecoveryStageKey(scope, "authority", runId, "graph"));
        _ = activeFence;

        return Task.FromResult<AuthorityGraphCheckpointPredecessor?>(null);
    }

    public Task<AnalysisRecoveryClaim> ClaimAsync(
        AnalysisRecoveryStageKey key, string inputVersion, Guid owner, int leaseSeconds, int maxAttempts,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DemandScope(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(inputVersion);

        if (owner == Guid.Empty || leaseSeconds <= 0 || maxAttempts <= 0)
            throw new ArgumentException("A reclaimable stage requires an owner, lease, and attempt budget.");

        lock (_gate)
        {
            return Task.FromResult(ClaimCore(key, inputVersion, owner, leaseSeconds, maxAttempts, replaceInputs: false));
        }
    }

    public Task<AnalysisRecoveryClaim> ClaimForAuthorityInputsAsync(
        AnalysisRecoveryStageKey key, string inputVersion, Guid owner, int leaseSeconds, int maxAttempts,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DemandScope(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(inputVersion);

        if (!string.Equals(key.Pipeline, "authority", StringComparison.Ordinal))
            throw new ArgumentException("Only unsealed Authority stages can replace a checkpoint.", nameof(key));

        if (owner == Guid.Empty || leaseSeconds <= 0 || maxAttempts <= 0)
            throw new ArgumentException("A reclaimable stage requires an owner, lease, and attempt budget.");

        lock (_gate)
        {
            return Task.FromResult(ClaimCore(key, inputVersion, owner, leaseSeconds, maxAttempts, replaceInputs: true));
        }
    }

    public Task<bool> IsCurrentAsync(AnalysisRecoveryStageKey key, string inputVersion, string resultReference,
        IArchLucidUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(unitOfWork);
        DemandScope(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(inputVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(resultReference);

        lock (_gate)
        {
            bool current = _stages.TryGetValue(Id(key), out StoredStage? stored)
                && stored.State == "succeeded"
                && stored.InputVersion == inputVersion
                && stored.ResultReference == resultReference;

            return Task.FromResult(current);
        }
    }

    public Task<bool> RenewAsync(
        AnalysisRecoveryStageKey key, Guid owner, long fence, int leaseSeconds, CancellationToken cancellationToken) =>
        MutateOwnedAsync(key, owner, fence, cancellationToken, stored =>
        {
            if (leaseSeconds <= 0)
                throw new ArgumentException("Renewal requires a positive lease.", nameof(leaseSeconds));

            stored.LeaseUntilUtc = UtcNow().AddSeconds(leaseSeconds);
        });

    public Task<bool> CompleteAsync(
        AnalysisRecoveryStageKey key, Guid owner, long fence, string resultReference,
        IArchLucidUnitOfWork? unitOfWork, CancellationToken cancellationToken)
    {
        _ = unitOfWork;
        ArgumentException.ThrowIfNullOrWhiteSpace(resultReference);

        return MutateOwnedAsync(key, owner, fence, cancellationToken, stored =>
        {
            stored.State = "succeeded";
            stored.Owner = null;
            stored.LeaseUntilUtc = null;
            stored.ResultReference = resultReference;
            stored.CoverageReason = null;
        });
    }

    public Task<bool> ReleaseWithCoverageReasonAsync(
        AnalysisRecoveryStageKey key, Guid owner, long fence, string reason, CancellationToken cancellationToken)
    {
        string known = AnalysisCoverageReasons.RequireKnown(reason);

        return MutateOwnedAsync(key, owner, fence, cancellationToken, stored =>
        {
            stored.State = "failed";
            stored.Owner = null;
            stored.LeaseUntilUtc = null;
            stored.CoverageReason = known;
        });
    }

    public Task<bool> ReleaseAsync(
        AnalysisRecoveryStageKey key, Guid owner, long fence, bool retryable, CancellationToken cancellationToken) =>
        MutateOwnedAsync(key, owner, fence, cancellationToken, stored =>
        {
            stored.State = retryable ? "retry" : "failed";
            stored.Owner = null;
            stored.LeaseUntilUtc = null;
        });

    private AnalysisRecoveryClaim ClaimCore(
        AnalysisRecoveryStageKey key, string inputVersion, Guid owner, int leaseSeconds, int maxAttempts,
        bool replaceInputs)
    {
        StageId id = Id(key);

        if (!_stages.TryGetValue(id, out StoredStage? stored))
        {
            StoredStage created = new()
            {
                State = "running",
                InputVersion = inputVersion,
                Owner = owner,
                Fence = 1,
                Attempts = 1,
                LeaseUntilUtc = UtcNow().AddSeconds(leaseSeconds)
            };
            _stages[id] = created;

            return created.ToClaim();
        }

        bool sameInputs = stored.InputVersion == inputVersion;
        bool expiredRunning = stored.State == "running" && stored.LeaseUntilUtc is { } lease && lease <= UtcNow();
        bool reclaimable = (sameInputs && (stored.State == "retry" || expiredRunning))
            || (replaceInputs && !sameInputs && (stored.Owner is null || expiredRunning));

        if (!reclaimable)
            return stored.ToClaim();

        stored.Fence += 1;

        if (stored.Attempts >= maxAttempts)
        {
            stored.State = "failed";
            stored.Owner = null;
            stored.LeaseUntilUtc = null;

            return stored.ToClaim();
        }

        stored.Attempts += 1;
        stored.State = "running";
        stored.Owner = owner;
        stored.LeaseUntilUtc = UtcNow().AddSeconds(leaseSeconds);
        stored.CoverageReason = null;

        if (!sameInputs)
        {
            stored.InputVersion = inputVersion;
            stored.ResultReference = null;
        }

        return stored.ToClaim();
    }

    private Task<bool> MutateOwnedAsync(
        AnalysisRecoveryStageKey key, Guid owner, long fence, CancellationToken cancellationToken,
        Action<StoredStage> mutate)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DemandScope(key);

        if (owner == Guid.Empty || fence <= 0)
            return Task.FromResult(false);

        lock (_gate)
        {
            bool owned = _stages.TryGetValue(Id(key), out StoredStage? stored)
                && stored.State == "running"
                && stored.Owner == owner
                && stored.Fence == fence
                && stored.LeaseUntilUtc is { } lease
                && lease > UtcNow();

            if (!owned || stored is null)
                return Task.FromResult(false);

            mutate(stored);

            return Task.FromResult(true);
        }
    }

    private void DemandScope(AnalysisRecoveryStageKey key)
    {
        ArgumentNullException.ThrowIfNull(scopeProvider);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(key.Scope);

        if (key.RunId == Guid.Empty || key.Pipeline.Length is 0 or > 32 || key.Stage.Length is 0 or > 64)
            throw new ArgumentException("Invalid analysis recovery stage identity.", nameof(key));

        ScopeContext authorized = scopeProvider.GetCurrentScope();

        if (!key.Scope.Matches(authorized.TenantId, authorized.WorkspaceId, authorized.ProjectId))
            throw new InvalidOperationException("Analysis recovery requires the active project scope.");
    }

    private static StageId Id(AnalysisRecoveryStageKey key) =>
        new(key.Scope.TenantId, key.Scope.WorkspaceId, key.Scope.ProjectId, key.Pipeline, key.RunId, key.Stage);

    private static DateTime UtcNow() => TimeProvider.System.GetUtcNow().UtcDateTime;

    private readonly record struct StageId(
        Guid TenantId, Guid WorkspaceId, Guid ProjectId, string Pipeline, Guid RunId, string Stage);

    private sealed class StoredStage
    {
        public string State { get; set; } = string.Empty;
        public string InputVersion { get; set; } = string.Empty;
        public string? ResultReference { get; set; }
        public string? CoverageReason { get; set; }
        public Guid? Owner { get; set; }
        public long Fence { get; set; }
        public int Attempts { get; set; }
        public DateTime? LeaseUntilUtc { get; set; }

        public AnalysisRecoveryClaim ToClaim() => new()
        {
            State = State,
            InputVersion = InputVersion,
            ResultReference = ResultReference,
            CoverageReason = CoverageReason,
            Owner = Owner,
            Fence = Fence,
            Attempts = Attempts,
            LeaseUntilUtc = LeaseUntilUtc
        };
    }
}
