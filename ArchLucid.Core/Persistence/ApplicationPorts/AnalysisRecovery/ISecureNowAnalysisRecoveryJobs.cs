using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

public interface ISecureNowAnalysisRecoveryJobs
{
    Task<SecureNowAnalysisRecoveryJob> AdmitAsync(
        ProjectScopeKey scope, Guid snapshotId, string? subscriptionId, bool fullRecompute, string inputVersion,
        DateTime admittedUtc, DateTime deadlineUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ListPendingAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>
    /// Scheduled tenant-catalog reconciliation. Recover only scoped current captures that lack a durable admission.
    /// This operation neither writes inventory nor executes analysis.
    /// </summary>
    Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ReconcileInventoryAdmissionsAsync(
        Guid tenantId, SecureNowAnalysisRecoveryAdmission admission, CancellationToken cancellationToken);


    Task<SecureNowAnalysisRecoveryJob?> TryGetAsync(
        ProjectScopeKey scope, Guid snapshotId, CancellationToken cancellationToken);

    Task RecordOutcomeAsync(SecureNowAnalysisRecoveryJob job, string outcome, CancellationToken cancellationToken);
}
