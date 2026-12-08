using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

public interface IAzureAiWorkloadIdentityBindingsQueryService
{
    Task<AzureAiWorkloadIdentityBindingsResponse?> TryListForSnapshotAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default);
}

public sealed class AzureAiWorkloadIdentityBindingsQueryService(IAzureInventorySnapshotRepository inventory)
    : IAzureAiWorkloadIdentityBindingsQueryService
{
    public async Task<AzureAiWorkloadIdentityBindingsResponse?> TryListForSnapshotAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (snapshotId == Guid.Empty || scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty
            || scope.ProjectId == Guid.Empty)
        {
            return null;
        }

        AzureInventorySnapshotRecord? header =
            await inventory.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken).ConfigureAwait(false);

        if (header is null || header.SnapshotId != snapshotId || header.TenantId != scope.TenantId
            || header.WorkspaceId != scope.WorkspaceId || header.ProjectId != scope.ProjectId)
        {
            return null;
        }

        IReadOnlyList<AzureAiWorkloadIdentityBindingRecord> materialized =
            await inventory.ListMaterializedAiWorkloadIdentityBindingsAsync(scope, snapshotId, cancellationToken)
                .ConfigureAwait(false) ?? [];

        List<AzureAiWorkloadIdentityBindingSummary> items;

        if (materialized.Count > 0)
        {
            items = materialized
                .Select(AzureAiWorkloadIdentityBindingApiMapper.MapFromRecord)
                .ToList();
        }
        else
        {
            AzureInventorySnapshotDetailReadModel? detail =
                await inventory.TryGetSnapshotDetailAsync(scope, snapshotId, cancellationToken).ConfigureAwait(false);

            if (detail is null)
            {
                return null;
            }

            IReadOnlyList<AzureAiWorkloadIdentityBinding> bindings = AzureAiWorkloadIdentityBinder.BindAll(detail);
            items = bindings
                .Select(AzureAiWorkloadIdentityBindingApiMapper.Map)
                .ToList();
        }

        return new AzureAiWorkloadIdentityBindingsResponse
        {
            SnapshotId = snapshotId,
            Items = items,
        };
    }
}