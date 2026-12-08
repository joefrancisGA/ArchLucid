using ArchLucid.Contracts.Common;
using System.Data;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.InfraEvidence;

public interface IProjectScopedOperationalSecurityFindingRepository
{
    Task<OperationalSecurityFindingRecord?> TryGetByNaturalKeyInScopeAsync(
        ProjectScopeKey scope,
        CloudProvider provider,
        string sourceSystem,
        string sourceFindingId,
        CancellationToken cancellationToken = default);

    Task<OperationalSecurityFindingRecord?> TryGetByIdInScopeAsync(
        ProjectScopeKey scope,
        Guid findingId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByIdsInScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<Guid> findingIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByScopeAsync(
        ProjectScopeKey scope,
        OperationalSecurityFindingStatus? status,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OperationalSecurityFindingMetadataRecord>> ListMetadataByFindingInScopeAsync(
        ProjectScopeKey scope,
        Guid findingId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OperationalSecurityFindingMetadataRecord>> ListMetadataByFindingIdsInScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<Guid> findingIds,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)> ListByCloudResourceIdPagedInScopeAsync(
        ProjectScopeKey scope,
        Guid cloudResourceId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByCloudResourceIdInScopeAsync(
        ProjectScopeKey scope,
        Guid cloudResourceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> ListFindingIdsByPathIdInScopeAsync(
        ProjectScopeKey scope,
        Guid pathId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> ListFindingIdsBySnapshotInScopeAsync(
        ProjectScopeKey scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default);

    Task<RemediationFactoryFindingMetricsAggregate> GetFactoryFindingMetricsAggregateInScopeAsync(
        ProjectScopeKey scope,
        DateTime weekStartUtc,
        DateTime utcNow,
        CancellationToken cancellationToken = default);

    Task<int> CountOpenOrRecurredInScopeAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default);

    Task<int> CountOutcomeRecurrencePairsInScopeAsync(
        ProjectScopeKey scope,
        DateTime windowStartUtc,
        DateTime windowEndUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OperationalSecurityFindingObservationRecord>> ListObservationsByFindingInScopeAsync(
        ProjectScopeKey scope,
        Guid findingId,
        CancellationToken cancellationToken = default);

    Task<bool> TryCloseVerifiedAdvisoryInScopeAsync(
        ProjectScopeKey scope,
        OperationalSecurityFindingRecord observedFinding,
        Guid instanceId,
        Guid verificationSnapshotId,
        DateTime snapshotCapturedUtc,
        DateTime verifiedUtc,
        CancellationToken cancellationToken = default) => Task.FromResult(false);

    Task UpdateInScopeAsync(
        ProjectScopeKey scope,
        OperationalSecurityFindingMutation mutation,
        IReadOnlyList<OperationalSecurityFindingMetadataMutation> metadata,
        OperationalSecurityFindingObservationMutation? observation,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);
}

public interface IProjectScopedRemediationInstanceRepository
{
    Task InsertInstanceInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceRecord instance,
        CancellationToken cancellationToken = default);

    Task InsertEvidenceInScopeAsync(
        ProjectScopeKey scope,
        RemediationEvidenceRecord evidence,
        CancellationToken cancellationToken = default);

    /// <summary>Atomic, scoped, rowversion-checked approval and evidence commit.</summary>
    Task CommitApprovalInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceMutation mutation,
        RemediationEvidenceRecord evidence,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    Task CommitVerificationInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceMutation mutation,
        RemediationEvidenceRecord evidence,
        CancellationToken cancellationToken = default);

    Task UpdateInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceMutation mutation,
        CancellationToken cancellationToken = default,
        System.Data.IDbConnection? connection = null,
        System.Data.IDbTransaction? transaction = null);

    Task<RemediationInstanceRecord?> TryGetByIdInScopeAsync(
        ProjectScopeKey scope,
        Guid instanceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RemediationEvidenceRecord>> ListEvidenceByInstanceInScopeAsync(
        ProjectScopeKey scope,
        Guid instanceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RemediationInstanceRecord>> ListByScopeAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, int>> CountOpenInstancesByStatusInScopeAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default);

    Task<RemediationFactoryInstanceMetricsAggregate> GetFactoryInstanceMetricsAggregateInScopeAsync(
        ProjectScopeKey scope,
        DateTime weekStartUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, RemediationInstanceRecord>> ListLatestApprovedByFindingIdsInScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyCollection<Guid> findingIds,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<RemediationInstanceRecord> Items, int TotalCount)> ListByCloudResourceIdPagedInScopeAsync(
        ProjectScopeKey scope,
        Guid cloudResourceId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RemediationInstanceRecord>> ListByFindingIdInScopeAsync(
        ProjectScopeKey scope,
        Guid findingId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Query by control within project scope. Implementations must preserve repository
    /// query pushdown; the scoped port must not silently scan an entire tenant.
    /// </summary>
    Task<IReadOnlyList<RemediationInstanceRecord>> ListByControlIdInScopeAsync(
        ProjectScopeKey scope,
        Guid controlId,
        CancellationToken cancellationToken = default);

}

public interface IProjectScopedAuditAssessmentRepository
{
    Task InsertInScopeAsync(
        ProjectScopeKey scope,
        AuditAssessmentCreateMutation mutation,
        CancellationToken cancellationToken = default);

    Task<AuditAssessmentRecord?> TryGetByIdInScopeAsync(
        ProjectScopeKey scope,
        Guid assessmentId,
        CancellationToken cancellationToken = default);

    Task UpdateStatusInScopeAsync(
        ProjectScopeKey scope,
        AuditAssessmentStatusMutation mutation,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditAssessmentRecord>> ListActiveByScopeAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default);
}

public interface IProjectScopedAuditEvidenceSnapshotRepository
{
    Task InsertSnapshotInScopeAsync(
        ProjectScopeKey scope,
        AuditEvidenceSnapshotPersistRequest request,
        CancellationToken cancellationToken = default);

    Task<AuditEvidenceSnapshotHeaderRecord?> TryGetHeaderInScopeAsync(
        ProjectScopeKey scope,
        Guid auditEvidenceSnapshotId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditEvidenceSnapshotItemRecord>> ListItemsInScopeAsync(
        ProjectScopeKey scope,
        Guid auditEvidenceSnapshotId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditEvidenceSnapshotHeaderRecord>> ListByAssessmentInScopeAsync(
        ProjectScopeKey scope,
        Guid assessmentId,
        CancellationToken cancellationToken = default);

    Task InsertBaselineInScopeAsync(
        ProjectScopeKey scope,
        AuditEvidenceBaselineRecord baseline,
        CancellationToken cancellationToken = default);

    Task<AuditEvidenceBaselineRecord?> TryGetBaselineByNameInScopeAsync(
        ProjectScopeKey scope,
        Guid assessmentId,
        string baselineName,
        CancellationToken cancellationToken = default);

    Task UpdateItemFreshnessInScopeAsync(
        ProjectScopeKey scope,
        Guid auditEvidenceSnapshotId,
        IReadOnlyList<AuditEvidenceFreshnessItemUpdate> updates,
        CancellationToken cancellationToken = default);
}
