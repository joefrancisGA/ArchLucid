using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence.PilotIngress;

internal sealed class PilotIngressInMemoryRemediationInstanceRepository : IRemediationInstanceRepository
{
    public List<RemediationInstanceRecord> Instances { get; } = [];

    public List<RemediationEvidenceRecord> Evidence { get; } = [];

    public Task InsertInstanceAsync(RemediationInstanceRecord instance, CancellationToken cancellationToken = default)
    {
        Instances.Add(instance);
        return Task.CompletedTask;
    }

    public Task UpdateInstanceInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceMutation mutation,
        CancellationToken cancellationToken = default,
        System.Data.IDbConnection? connection = null,
        System.Data.IDbTransaction? transaction = null)
    {
        int index = Instances.FindIndex(row =>
            row.InstanceId == mutation.InstanceId
            && scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId));

        if (index < 0)
            throw new InvalidOperationException("Scoped remediation instance was not found.");

        Instances[index] = mutation.ApplyTo(Instances[index]);
        return Task.CompletedTask;
    }

    public Task CommitVerificationInScopeAsync(
        ProjectScopeKey scope,
        RemediationInstanceMutation mutation,
        RemediationEvidenceRecord evidence,
        CancellationToken cancellationToken = default)
    {
        int index = Instances.FindIndex(row =>
            row.InstanceId == mutation.InstanceId
            && scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId));

        if (index < 0 || evidence.InstanceId != mutation.InstanceId)
            throw new InvalidOperationException("Scoped verification mismatch.");

        Instances[index] = mutation.ApplyTo(Instances[index]);
        Evidence.Add(evidence);
        return Task.CompletedTask;
    }

    public Task<RemediationInstanceRecord?> TryGetByIdAsync(
        Guid tenantId,
        Guid instanceId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Instances.FirstOrDefault(item => item.TenantId == tenantId && item.InstanceId == instanceId));

    public Task InsertEvidenceAsync(RemediationEvidenceRecord evidence, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<IReadOnlyList<RemediationEvidenceRecord>> ListEvidenceByInstanceAsync(
        Guid tenantId,
        Guid instanceId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RemediationEvidenceRecord>>([]);

    public Task<IReadOnlyList<RemediationInstanceRecord>> ListByTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RemediationInstanceRecord>>(Instances.Where(item => item.TenantId == tenantId).ToList());

    public Task<(IReadOnlyList<RemediationInstanceRecord> Items, int TotalCount)> ListByCloudResourceIdPagedAsync(
        Guid tenantId,
        Guid cloudResourceId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<(IReadOnlyList<RemediationInstanceRecord> Items, int TotalCount)>(([], 0));

    public Task<IReadOnlyList<RemediationInstanceRecord>> ListByFindingIdAsync(
        Guid tenantId,
        Guid findingId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RemediationInstanceRecord>>([]);
}

internal sealed class PilotIngressInMemoryRemediationPatternRepository : IRemediationPatternRepository
{
    public List<RemediationPatternVersionRecord> Versions { get; } = [];

    public Task<RemediationPatternVersionRecord?> TryGetVersionAsync(
        Guid tenantId,
        Guid patternId,
        string version,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Versions.FirstOrDefault(row =>
            row.TenantId == tenantId && row.PatternId == patternId && row.Version == version));

    public Task InsertDraftWithVersionAsync(
        RemediationPatternRecord pattern,
        RemediationPatternVersionRecord firstVersion,
        CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task InsertVersionAsync(RemediationPatternVersionRecord version, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task UpdateVersionAsync(RemediationPatternVersionRecord version, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task UpdatePatternAsync(RemediationPatternRecord pattern, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<RemediationPatternRecord?> TryGetPatternByIdAsync(Guid tenantId, Guid patternId, CancellationToken cancellationToken = default) =>
        Task.FromResult<RemediationPatternRecord?>(null);

    public Task<RemediationPatternRecord?> TryGetPatternByKeyAsync(Guid tenantId, string patternKey, CancellationToken cancellationToken = default) =>
        Task.FromResult<RemediationPatternRecord?>(null);

    public Task<IReadOnlyList<RemediationPatternRecord>> ListPatternsAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RemediationPatternRecord>>([]);

    public Task<IReadOnlyList<RemediationPatternVersionRecord>> ListVersionsByPatternAsync(Guid tenantId, Guid patternId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RemediationPatternVersionRecord>>([]);

    public Task<RemediationPatternApprovedVersionRecord?> TryGetCurrentApprovedVersionAsync(
        Guid tenantId,
        Guid patternId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<RemediationPatternApprovedVersionRecord?>(null);

    public Task<IReadOnlyList<RemediationPatternApprovedVersionRecord>> ListApprovedVersionsForTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RemediationPatternApprovedVersionRecord>>([]);
}

internal sealed class PilotIngressInMemorySnapshotRepository : IAzureInventorySnapshotRepository
{
    public Dictionary<Guid, AzureInventorySnapshotDetailReadModel> Snapshots { get; } = [];

    public Task InsertHeaderAsync(AzureInventorySnapshotRecord record, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<AzureInventorySnapshotRecord?> TryGetByPackageIdAsync(
        ScopeContext scope,
        Guid packageId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<AzureInventorySnapshotRecord?>(null);

    public Task<AzureInventorySnapshotDetailReadModel?> TryGetCanonicalSnapshotDetailAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default) =>
        TryGetSnapshotDetailAsync(scope, snapshotId, cancellationToken);

    public Task MaterializeSnapshotAsync(
        ScopeContext scope,
        Guid snapshotId,
        AzureInventorySnapshotMaterializeWriteRequest writeRequest,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<Guid?> TryGetPriorMaterializedSnapshotIdAsync(
        ScopeContext scope,
        string subscriptionId,
        Guid newerSnapshotId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<Guid?>(null);

    public Task<AzureInventorySnapshotRecord?> TryGetBySnapshotIdAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
    {
        if (!Snapshots.TryGetValue(snapshotId, out AzureInventorySnapshotDetailReadModel? detail))
            return Task.FromResult<AzureInventorySnapshotRecord?>(null);

        AzureInventorySnapshotRecord header = detail.Header;

        return header.TenantId == scope.TenantId
               && header.WorkspaceId == scope.WorkspaceId
               && header.ProjectId == scope.ProjectId
            ? Task.FromResult<AzureInventorySnapshotRecord?>(header)
            : Task.FromResult<AzureInventorySnapshotRecord?>(null);
    }

    public Task<AzureInventorySnapshotDetailReadModel?> TryGetSnapshotDetailAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
    {
        if (!Snapshots.TryGetValue(snapshotId, out AzureInventorySnapshotDetailReadModel? detail))
            return Task.FromResult<AzureInventorySnapshotDetailReadModel?>(null);

        return detail.Header.TenantId == scope.TenantId
               && detail.Header.WorkspaceId == scope.WorkspaceId
               && detail.Header.ProjectId == scope.ProjectId
            ? Task.FromResult<AzureInventorySnapshotDetailReadModel?>(detail)
            : Task.FromResult<AzureInventorySnapshotDetailReadModel?>(null);
    }

    public Task<(IReadOnlyList<AzureInventorySnapshotRecord> Items, int TotalCount)> ListSnapshotsAsync(
        ScopeContext scope,
        int page,
        int pageSize,
        string? subscriptionId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<(IReadOnlyList<AzureInventorySnapshotRecord>, int)>(([], 0));

    public Task<(IReadOnlyList<AzureInventoryResourceRecord> Items, int TotalCount)?> ListResourcesBySnapshotIdPagedAsync(
        ScopeContext scope,
        Guid snapshotId,
        int page,
        int pageSize,
        Guid? cloudResourceId = null,
        CancellationToken cancellationToken = default)
    {
        if (!Snapshots.TryGetValue(snapshotId, out AzureInventorySnapshotDetailReadModel? detail))
            return Task.FromResult<(IReadOnlyList<AzureInventoryResourceRecord> Items, int TotalCount)?>(null);

        IEnumerable<AzureInventoryResourceRecord> resources = detail.Resources;

        if (cloudResourceId is Guid resourceId && resourceId != Guid.Empty)
            resources = resources.Where(resource => resource.CloudResourceId == resourceId);

        IReadOnlyList<AzureInventoryResourceRecord> items = resources.Take(pageSize).ToList();
        return Task.FromResult<(IReadOnlyList<AzureInventoryResourceRecord> Items, int TotalCount)?>((items, items.Count));
    }

    public Task<IReadOnlyList<AzureInventoryResourcePropertyReadModel>> ListResourcePropertiesByResourceRowIdAsync(
        ScopeContext scope,
        Guid snapshotId,
        Guid resourceRowId,
        CancellationToken cancellationToken = default)
    {
        if (!Snapshots.TryGetValue(snapshotId, out AzureInventorySnapshotDetailReadModel? detail))
            return Task.FromResult<IReadOnlyList<AzureInventoryResourcePropertyReadModel>>([]);

        return Task.FromResult<IReadOnlyList<AzureInventoryResourcePropertyReadModel>>(
            detail.Properties.Where(item => item.ResourceRowId == resourceRowId).ToList());
    }

    public Task<AzureInventorySnapshotDeleteResult> TryDeleteSnapshotAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new AzureInventorySnapshotDeleteResult { Outcome = AzureInventorySnapshotDeleteOutcome.NotFound });
}