using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.InfraEvidence;

public sealed class ProjectScopedOperationalSecurityFindingRepositoryAdapter(
    IOperationalSecurityFindingRepository inner) : IProjectScopedOperationalSecurityFindingRepository
{
    public Task<OperationalSecurityFindingRecord?> TryGetByNaturalKeyInScopeAsync(ProjectScopeKey scope, CloudProvider provider, string sourceSystem, string sourceFindingId, CancellationToken cancellationToken = default) =>
        inner.TryGetByNaturalKeyInScopeAsync(scope, provider, sourceSystem, sourceFindingId, cancellationToken);

    public Task<OperationalSecurityFindingRecord?> TryGetByIdInScopeAsync(ProjectScopeKey scope, Guid findingId, CancellationToken cancellationToken = default) =>
        inner.TryGetByIdInScopeAsync(scope, findingId, cancellationToken);

    public Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByIdsInScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<Guid> findingIds,
        CancellationToken cancellationToken = default) =>
        inner.ListByIdsInScopeAsync(scope, findingIds, cancellationToken);

    public Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByScopeAsync(ProjectScopeKey scope, OperationalSecurityFindingStatus? status, CancellationToken cancellationToken = default) =>
        inner.ListByScopeAsync(scope, status, cancellationToken);

    public Task<IReadOnlyList<OperationalSecurityFindingMetadataRecord>> ListMetadataByFindingInScopeAsync(ProjectScopeKey scope, Guid findingId, CancellationToken cancellationToken = default) =>
        inner.ListMetadataByFindingInScopeAsync(scope, findingId, cancellationToken);

    public Task<IReadOnlyList<OperationalSecurityFindingMetadataRecord>> ListMetadataByFindingIdsInScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<Guid> findingIds,
        CancellationToken cancellationToken = default) =>
        inner.ListMetadataByFindingIdsInScopeAsync(scope, findingIds, cancellationToken);

    public Task<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)> ListByCloudResourceIdPagedInScopeAsync(ProjectScopeKey scope, Guid cloudResourceId, int page, int pageSize, CancellationToken cancellationToken = default) =>
        inner.ListByCloudResourceIdPagedInScopeAsync(scope, cloudResourceId, page, pageSize, cancellationToken);

    public Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByCloudResourceIdInScopeAsync(
        ProjectScopeKey scope, Guid cloudResourceId, CancellationToken cancellationToken = default) =>
        inner.ListByCloudResourceIdInScopeAsync(scope, cloudResourceId, cancellationToken);

    public Task<IReadOnlyList<Guid>> ListFindingIdsByPathIdInScopeAsync(ProjectScopeKey scope, Guid pathId, CancellationToken cancellationToken = default) =>
        inner.ListFindingIdsByPathIdInScopeAsync(scope, pathId, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> ListFindingIdsBySnapshotInScopeAsync(
        ProjectScopeKey scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default) =>
        inner.ListFindingIdsBySnapshotInScopeAsync(scope, snapshotId, cancellationToken);

    public Task<RemediationFactoryFindingMetricsAggregate> GetFactoryFindingMetricsAggregateInScopeAsync(
        ProjectScopeKey scope,
        DateTime weekStartUtc,
        DateTime utcNow,
        CancellationToken cancellationToken = default) =>
        inner.GetFactoryFindingMetricsAggregateInScopeAsync(scope, weekStartUtc, utcNow, cancellationToken);

    public Task<int> CountOpenOrRecurredInScopeAsync(ProjectScopeKey scope, CancellationToken cancellationToken = default) =>
        inner.CountOpenOrRecurredInScopeAsync(scope, cancellationToken);

    public Task<int> CountOutcomeRecurrencePairsInScopeAsync(
        ProjectScopeKey scope,
        DateTime windowStartUtc,
        DateTime windowEndUtc,
        CancellationToken cancellationToken = default) =>
        inner.CountOutcomeRecurrencePairsInScopeAsync(scope, windowStartUtc, windowEndUtc, cancellationToken);

    public Task<IReadOnlyList<OperationalSecurityFindingObservationRecord>> ListObservationsByFindingInScopeAsync(ProjectScopeKey scope, Guid findingId, CancellationToken cancellationToken = default) =>
        inner.ListObservationsByFindingInScopeAsync(scope, findingId, cancellationToken);

    public Task<bool> TryCloseVerifiedAdvisoryInScopeAsync(
        ProjectScopeKey scope,
        OperationalSecurityFindingRecord observedFinding,
        Guid instanceId,
        Guid verificationSnapshotId,
        DateTime snapshotCapturedUtc,
        DateTime verifiedUtc,
        CancellationToken cancellationToken = default) =>
        inner.TryCloseVerifiedAdvisoryInScopeAsync(scope, observedFinding, instanceId, verificationSnapshotId,
            snapshotCapturedUtc, verifiedUtc, cancellationToken);

    public Task UpdateInScopeAsync(
        ProjectScopeKey scope,
        OperationalSecurityFindingMutation mutation,
        IReadOnlyList<OperationalSecurityFindingMetadataMutation> metadata,
        OperationalSecurityFindingObservationMutation? observation,
        CancellationToken cancellationToken = default,
        System.Data.IDbConnection? connection = null,
        System.Data.IDbTransaction? transaction = null) =>
        inner.UpdateInScopeAsync(scope, mutation, metadata, observation, cancellationToken, connection, transaction);
}

public sealed class ProjectScopedRemediationInstanceRepositoryAdapter(
    IRemediationInstanceRepository inner) : IProjectScopedRemediationInstanceRepository
{
    public Task InsertInstanceInScopeAsync(ProjectScopeKey scope, RemediationInstanceRecord instance, CancellationToken cancellationToken = default) =>
        inner.InsertInstanceInScopeAsync(scope, instance, cancellationToken);

    public Task InsertEvidenceInScopeAsync(ProjectScopeKey scope, RemediationEvidenceRecord evidence, CancellationToken cancellationToken = default) =>
        inner.InsertEvidenceInScopeAsync(scope, evidence, cancellationToken);

    public Task CommitApprovalInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceMutation mutation,
        RemediationEvidenceRecord evidence,
        CancellationToken cancellationToken = default,
        System.Data.IDbConnection? connection = null,
        System.Data.IDbTransaction? transaction = null) =>
        inner.CommitApprovalInScopeAsync(scope, mutation, evidence, cancellationToken, connection, transaction);

    public Task CommitVerificationInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceMutation mutation,
        RemediationEvidenceRecord evidence,
        CancellationToken cancellationToken = default) =>
        inner.CommitVerificationInScopeAsync(scope, mutation, evidence, cancellationToken);

    public Task UpdateInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceMutation mutation,
        CancellationToken cancellationToken = default,
        System.Data.IDbConnection? connection = null,
        System.Data.IDbTransaction? transaction = null) =>
        inner.UpdateInstanceInScopeAsync(scope, mutation, cancellationToken, connection, transaction);

    public Task<RemediationInstanceRecord?> TryGetByIdInScopeAsync(ProjectScopeKey scope, Guid instanceId, CancellationToken cancellationToken = default) =>
        inner.TryGetByIdInScopeAsync(scope, instanceId, cancellationToken);

    public Task<IReadOnlyList<RemediationEvidenceRecord>> ListEvidenceByInstanceInScopeAsync(ProjectScopeKey scope, Guid instanceId, CancellationToken cancellationToken = default) =>
        inner.ListEvidenceByInstanceInScopeAsync(scope, instanceId, cancellationToken);

    public Task<IReadOnlyList<RemediationInstanceRecord>> ListByScopeAsync(ProjectScopeKey scope, CancellationToken cancellationToken = default) =>
        inner.ListByScopeAsync(scope, cancellationToken);

    public Task<IReadOnlyDictionary<string, int>> CountOpenInstancesByStatusInScopeAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default) =>
        inner.CountOpenInstancesByStatusInScopeAsync(scope, cancellationToken);

    public Task<RemediationFactoryInstanceMetricsAggregate> GetFactoryInstanceMetricsAggregateInScopeAsync(
        ProjectScopeKey scope,
        DateTime weekStartUtc,
        CancellationToken cancellationToken = default) =>
        inner.GetFactoryInstanceMetricsAggregateInScopeAsync(scope, weekStartUtc, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, RemediationInstanceRecord>> ListLatestApprovedByFindingIdsInScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyCollection<Guid> findingIds,
        CancellationToken cancellationToken = default) =>
        inner.ListLatestApprovedByFindingIdsInScopeAsync(scope, findingIds, cancellationToken);

    public Task<(IReadOnlyList<RemediationInstanceRecord> Items, int TotalCount)> ListByCloudResourceIdPagedInScopeAsync(ProjectScopeKey scope, Guid cloudResourceId, int page, int pageSize, CancellationToken cancellationToken = default) =>
        inner.ListByCloudResourceIdPagedInScopeAsync(scope, cloudResourceId, page, pageSize, cancellationToken);

    public Task<IReadOnlyList<RemediationInstanceRecord>> ListByFindingIdInScopeAsync(ProjectScopeKey scope, Guid findingId, CancellationToken cancellationToken = default) =>
        inner.ListByFindingIdInScopeAsync(scope, findingId, cancellationToken);

    public Task<IReadOnlyList<RemediationInstanceRecord>> ListByControlIdInScopeAsync(
        ProjectScopeKey scope,
        Guid controlId,
        CancellationToken cancellationToken = default) =>
        inner.ListByControlIdInScopeAsync(scope, controlId, cancellationToken);
}

public sealed class ProjectScopedAuditAssessmentRepositoryAdapter(
    IAuditAssessmentRepository inner) : IProjectScopedAuditAssessmentRepository
{
    public Task InsertInScopeAsync(ProjectScopeKey scope, AuditAssessmentCreateMutation mutation, CancellationToken cancellationToken = default) =>
        inner.InsertInScopeAsync(scope, mutation, cancellationToken);

    public Task<AuditAssessmentRecord?> TryGetByIdInScopeAsync(ProjectScopeKey scope, Guid assessmentId, CancellationToken cancellationToken = default) =>
        inner.TryGetByIdInScopeAsync(scope, assessmentId, cancellationToken);

    public Task UpdateStatusInScopeAsync(ProjectScopeKey scope, AuditAssessmentStatusMutation mutation, CancellationToken cancellationToken = default) =>
        inner.UpdateStatusInScopeAsync(scope, mutation, cancellationToken);

    public Task<IReadOnlyList<AuditAssessmentRecord>> ListActiveByScopeAsync(ProjectScopeKey scope, CancellationToken cancellationToken = default) =>
        inner.ListActiveByScopeAsync(scope, cancellationToken);
}

public sealed class ProjectScopedAuditEvidenceSnapshotRepositoryAdapter(
    IAuditEvidenceSnapshotRepository inner) : IProjectScopedAuditEvidenceSnapshotRepository
{
    public Task InsertSnapshotInScopeAsync(ProjectScopeKey scope, AuditEvidenceSnapshotPersistRequest request, CancellationToken cancellationToken = default) =>
        inner.InsertSnapshotInScopeAsync(scope, request, cancellationToken);

    public Task<AuditEvidenceSnapshotHeaderRecord?> TryGetHeaderInScopeAsync(ProjectScopeKey scope, Guid auditEvidenceSnapshotId, CancellationToken cancellationToken = default) =>
        inner.TryGetHeaderInScopeAsync(scope, auditEvidenceSnapshotId, cancellationToken);

    public Task<IReadOnlyList<AuditEvidenceSnapshotItemRecord>> ListItemsInScopeAsync(ProjectScopeKey scope, Guid auditEvidenceSnapshotId, CancellationToken cancellationToken = default) =>
        inner.ListItemsInScopeAsync(scope, auditEvidenceSnapshotId, cancellationToken);

    public Task<IReadOnlyList<AuditEvidenceSnapshotHeaderRecord>> ListByAssessmentInScopeAsync(ProjectScopeKey scope, Guid assessmentId, CancellationToken cancellationToken = default) =>
        inner.ListByAssessmentInScopeAsync(scope, assessmentId, cancellationToken);

    public Task InsertBaselineInScopeAsync(ProjectScopeKey scope, AuditEvidenceBaselineRecord baseline, CancellationToken cancellationToken = default) =>
        inner.InsertBaselineInScopeAsync(scope, baseline, cancellationToken);

    public Task<AuditEvidenceBaselineRecord?> TryGetBaselineByNameInScopeAsync(ProjectScopeKey scope, Guid assessmentId, string baselineName, CancellationToken cancellationToken = default) =>
        inner.TryGetBaselineByNameInScopeAsync(scope, assessmentId, baselineName, cancellationToken);

    public Task UpdateItemFreshnessInScopeAsync(ProjectScopeKey scope, Guid auditEvidenceSnapshotId, IReadOnlyList<AuditEvidenceFreshnessItemUpdate> updates, CancellationToken cancellationToken = default) =>
        inner.UpdateItemFreshnessInScopeAsync(scope, auditEvidenceSnapshotId, updates, cancellationToken);
}
