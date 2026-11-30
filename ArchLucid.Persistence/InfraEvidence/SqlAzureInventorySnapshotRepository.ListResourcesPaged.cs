using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Configuration;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;

using Dapper;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Persistence.InfraEvidence;

public sealed partial class SqlAzureInventorySnapshotRepository
{
    private static readonly string PagedVisibleResourceTypePredicate =
        AzureInventoryVisibleSnapshotProjection.BuildSqlResourceTypeVisiblePredicate("ResourceType");

    private static readonly string PagedVisibleAzureResourceIdPredicate =
        AzureInventoryVisibleSnapshotProjection.BuildSqlAzureResourceIdVisiblePredicate("AzureResourceId");

    private static readonly string PagedVisibleSqlDatabaseNamePredicate =
        AzureInventoryVisibleSnapshotProjection.BuildSqlNeverShowSqlDatabasePredicate("ResourceType", "AzureResourceId");

    [TenantScopeExempt(
        TenantScopeExemptReason.Operational,
        "Runtime visibility filter SQL; AzureInventoryResources scope via ScopeContext parameters.")]
    public async Task<(IReadOnlyList<AzureInventoryResourceRecord> Items, int TotalCount)?> ListResourcesBySnapshotIdPagedAsync(
        ScopeContext scope,
        Guid snapshotId,
        int page,
        int pageSize,
        Guid? cloudResourceId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        AzureInventorySnapshotRecord? header =
            await TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

        if (header is null)
        {
            return null;
        }

        (int safePage, int safePageSize) = PaginationDefaults.Normalize(page, pageSize);
        int skip = PaginationDefaults.ToSkip(safePage, safePageSize);
        bool filterByCloudResource = cloudResourceId is Guid resourceId && resourceId != Guid.Empty;
        string resourceFilter = filterByCloudResource ? "AND CloudResourceId = @CloudResourceId" : string.Empty;
        string neverShowFilter = $"""
                                   AND {PagedVisibleResourceTypePredicate}
                                   AND {PagedVisibleAzureResourceIdPredicate}
                                   AND {PagedVisibleSqlDatabaseNamePredicate}
                                   """;

        string countSql = $"""
                           SELECT COUNT(1)
                           FROM dbo.AzureInventoryResources
                           WHERE TenantId = @TenantId AND SnapshotId = @SnapshotId
                           {resourceFilter}
                           {neverShowFilter};
                           """
                           + PersistenceTenantScope.AndTripleWhere(PersistenceTenantScope.TrustedJobScope);

        string listSql = $"""
                          SELECT ResourceRowId, SnapshotId, TenantId, CloudResourceId, AzureResourceId,
                                 ResourceType, Region, ResourceGroup, SubscriptionId, ParentResourceId,
                                 SourceEvidenceReference
                          FROM dbo.AzureInventoryResources
                          WHERE TenantId = @TenantId AND SnapshotId = @SnapshotId
                          {resourceFilter}
                          {neverShowFilter}
                          ORDER BY AzureResourceId ASC, ResourceRowId ASC
                          OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY;
                          """
                          + PersistenceTenantScope.AndTripleWhere(PersistenceTenantScope.TrustedJobScope);

        object parameters = filterByCloudResource
            ? new
            {
                scope.TenantId,
                SnapshotId = snapshotId,
                CloudResourceId = cloudResourceId,
                Skip = skip,
                PageSize = safePageSize,
            }
            : new
            {
                scope.TenantId,
                SnapshotId = snapshotId,
                Skip = skip,
                PageSize = safePageSize,
            };

        using System.Data.IDbConnection conn =
            await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        int totalCount = await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(
                countSql,
                parameters,
                commandTimeout: DapperCommandTimeoutSeconds.Report,
                cancellationToken: cancellationToken));

        IEnumerable<AzureInventoryResourceRecord> rows = await conn.QueryAsync<AzureInventoryResourceRecord>(
            new CommandDefinition(
                listSql,
                parameters,
                commandTimeout: DapperCommandTimeoutSeconds.Report,
                cancellationToken: cancellationToken));

        return (rows.ToList(), totalCount);
    }
}
