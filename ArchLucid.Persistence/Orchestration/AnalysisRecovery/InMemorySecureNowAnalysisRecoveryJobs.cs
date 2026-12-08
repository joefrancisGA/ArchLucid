using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

/// <summary>
///     Process-local SecureNow admissions for StorageProvider=InMemory. SQL remains the tenant-catalog queue.
///     Inventory reconciliation has no snapshot table here, so it returns an empty set.
/// </summary>
public sealed class InMemorySecureNowAnalysisRecoveryJobs(IScopeContextProvider scopeProvider)
    : ISecureNowAnalysisRecoveryJobs
{
    private readonly object _gate = new();
    private readonly Dictionary<JobId, SecureNowAnalysisRecoveryJob> _jobs = [];

    public Task<SecureNowAnalysisRecoveryJob> AdmitAsync(
        ProjectScopeKey scope, Guid snapshotId, string? subscriptionId, bool fullRecompute, string inputVersion,
        DateTime admittedUtc, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DemandProjectScope(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(inputVersion);

        if (snapshotId == Guid.Empty)
            throw new ArgumentException("A snapshot identity is required.", nameof(snapshotId));

        JobId id = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId, snapshotId);

        lock (_gate)
        {
            if (_jobs.TryGetValue(id, out SecureNowAnalysisRecoveryJob? existing))
                return Task.FromResult(existing);

            SecureNowAnalysisRecoveryJob created = new()
            {
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                SnapshotId = snapshotId,
                SubscriptionId = subscriptionId,
                FullRecompute = fullRecompute,
                InputVersion = inputVersion,
                AdmittedUtc = admittedUtc,
                DeadlineUtc = deadlineUtc
            };
            _jobs[id] = created;

            return Task.FromResult(created);
        }
    }

    public Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ListPendingAsync(
        Guid tenantId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (tenantId == Guid.Empty || scopeProvider.GetCurrentScope().TenantId != tenantId)
            throw new InvalidOperationException("SecureNow recovery requires the selected tenant catalog.");

        lock (_gate)
        {
            SecureNowAnalysisRecoveryJob[] pending = _jobs.Values
                .Where(job => job.TenantId == tenantId && job.Outcome is null)
                .OrderBy(job => job.AdmittedUtc)
                .ThenBy(job => job.SnapshotId)
                .Take(4)
                .ToArray();

            return Task.FromResult<IReadOnlyList<SecureNowAnalysisRecoveryJob>>(pending);
        }
    }

    public Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ReconcileInventoryAdmissionsAsync(
        Guid tenantId, SecureNowAnalysisRecoveryAdmission admission, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(admission);
        ScopeContext current = scopeProvider.GetCurrentScope();

        if (tenantId == Guid.Empty || current.TenantId != tenantId
            || current.WorkspaceId != Guid.Empty || current.ProjectId != Guid.Empty)
        {
            throw new InvalidOperationException("Inventory reconciliation requires the selected tenant-worker scope.");
        }

        return Task.FromResult<IReadOnlyList<SecureNowAnalysisRecoveryJob>>([]);
    }

    public Task<SecureNowAnalysisRecoveryJob?> TryGetAsync(
        ProjectScopeKey scope, Guid snapshotId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DemandProjectScope(scope);

        lock (_gate)
        {
            _jobs.TryGetValue(new JobId(scope.TenantId, scope.WorkspaceId, scope.ProjectId, snapshotId),
                out SecureNowAnalysisRecoveryJob? job);

            return Task.FromResult(job);
        }
    }

    public Task RecordOutcomeAsync(SecureNowAnalysisRecoveryJob job, string outcome, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(job);
        ArgumentException.ThrowIfNullOrWhiteSpace(outcome);
        ProjectScopeKey scope = ProjectScopeKey.Create(job.TenantId, job.WorkspaceId, job.ProjectId);
        DemandProjectScope(scope);

        JobId id = new(job.TenantId, job.WorkspaceId, job.ProjectId, job.SnapshotId);

        lock (_gate)
        {
            if (_jobs.TryGetValue(id, out SecureNowAnalysisRecoveryJob? stored)
                && stored.Outcome is null
                && stored.InputVersion == job.InputVersion)
            {
                _jobs[id] = new SecureNowAnalysisRecoveryJob
                {
                    TenantId = stored.TenantId,
                    WorkspaceId = stored.WorkspaceId,
                    ProjectId = stored.ProjectId,
                    SnapshotId = stored.SnapshotId,
                    SubscriptionId = stored.SubscriptionId,
                    FullRecompute = stored.FullRecompute,
                    InputVersion = stored.InputVersion,
                    AdmittedUtc = stored.AdmittedUtc,
                    DeadlineUtc = stored.DeadlineUtc,
                    Outcome = outcome
                };
            }
        }

        return Task.CompletedTask;
    }

    private void DemandProjectScope(ProjectScopeKey scope)
    {
        ArgumentNullException.ThrowIfNull(scopeProvider);
        ArgumentNullException.ThrowIfNull(scope);
        ScopeContext active = scopeProvider.GetCurrentScope();

        if (!scope.Matches(active.TenantId, active.WorkspaceId, active.ProjectId))
            throw new InvalidOperationException("SecureNow recovery requires the active project scope.");
    }

    private readonly record struct JobId(Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid SnapshotId);
}
