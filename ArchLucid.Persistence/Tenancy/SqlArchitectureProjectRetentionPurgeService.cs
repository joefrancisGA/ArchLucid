using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Tenancy;

/// <summary>
///     Hard-deletes expired soft-deleted <c>dbo.Projects</c> in tenant catalogs (single or per-tenant topology).
/// </summary>
public sealed class SqlArchitectureProjectRetentionPurgeService(
    ITenantSqlConnectionFactory tenantPlaneConnectionFactory,
    ITenantRepository tenantRepository,
    IOptionsMonitor<SqlTopologyOptions> topologyOptions,
    ILogger<SqlArchitectureProjectRetentionPurgeService> logger) : IArchitectureProjectRetentionPurgeService
{
    private readonly ITenantSqlConnectionFactory _tenantPlaneConnectionFactory =
        tenantPlaneConnectionFactory ?? throw new ArgumentNullException(nameof(tenantPlaneConnectionFactory));

    private readonly ITenantRepository _tenantRepository =
        tenantRepository ?? throw new ArgumentNullException(nameof(tenantRepository));

    private readonly IOptionsMonitor<SqlTopologyOptions> _topologyOptions =
        topologyOptions ?? throw new ArgumentNullException(nameof(topologyOptions));

    private readonly ILogger<SqlArchitectureProjectRetentionPurgeService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<IReadOnlyList<ArchitectureProjectPurgeDeletion>> PurgeExpiredAsync(
        DateTimeOffset cutoffUtc,
        CancellationToken ct)
    {
        SqlTopologyOptions snapshot = _topologyOptions.CurrentValue;

        if (snapshot.Mode == SqlTopologyMode.SingleCatalog)
        {
            await using SqlConnection connection =
                await _tenantPlaneConnectionFactory.CreateOpenConnectionAsync(ct);

            return await PurgeOnConnectionAsync(connection, cutoffUtc, tenantId: null, ct);
        }

        List<ArchitectureProjectPurgeDeletion> all = [];

        IReadOnlyList<TenantRecord> tenants = await _tenantRepository.ListAsync(ct);

        foreach (TenantRecord tenant in tenants)
        {
            ct.ThrowIfCancellationRequested();

            if (tenant.Id == Guid.Empty || tenant.Id == ScopeIds.DefaultTenant)
                continue;

            try
            {
                using IDisposable boundary = AmbientScopeContext.Push(new ScopeContext { TenantId = tenant.Id });
                await using SqlConnection connection = await _tenantPlaneConnectionFactory.CreateOpenConnectionAsync(ct);

                all.AddRange(await PurgeOnConnectionAsync(connection, cutoffUtc, tenant.Id, ct));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                    _logger.LogWarning(
                        ex,
                        "Architecture project retention: purge failed for tenant {TenantId}.",
                        tenant.Id);
            }
        }

        return all;
    }

    private static async Task<IReadOnlyList<ArchitectureProjectPurgeDeletion>> PurgeOnConnectionAsync(
        SqlConnection connection,
        DateTimeOffset cutoffUtc,
        Guid? tenantId,
        CancellationToken ct)
    {
        const string sql = """
                           DECLARE @Out TABLE (ProjectId UNIQUEIDENTIFIER NOT NULL, TenantId UNIQUEIDENTIFIER NOT NULL, WorkspaceId UNIQUEIDENTIFIER NOT NULL);

                           DELETE FROM p
                           OUTPUT deleted.Id, deleted.TenantId, deleted.WorkspaceId INTO @Out
                           FROM dbo.Projects AS p
                           WHERE (@TenantId IS NULL OR p.TenantId = @TenantId)
                             AND p.IsDeleted = 1
                             AND p.DeletedUtc IS NOT NULL
                             AND p.DeletedUtc < @Cutoff
                             AND NOT EXISTS (SELECT 1 FROM dbo.TenantWorkspaces AS tw WHERE tw.DefaultProjectId = p.Id);

                           SELECT ProjectId, TenantId, WorkspaceId FROM @Out;
                           """;

        IEnumerable<SqlArchitectureProjectRetentionPurgeRow> rows = await connection.QueryAsync<SqlArchitectureProjectRetentionPurgeRow>(
            new CommandDefinition(sql, new { Cutoff = cutoffUtc, TenantId = tenantId }, cancellationToken: ct));

        List<ArchitectureProjectPurgeDeletion> list = new();

        foreach (SqlArchitectureProjectRetentionPurgeRow row in rows)

            list.Add(new ArchitectureProjectPurgeDeletion(row.ProjectId, row.TenantId, row.WorkspaceId));

        return list;
    }
}
