using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.InfraEvidence;

using Dapper;

namespace ArchLucid.Persistence.InfraEvidence;

public sealed partial class SqlSecurityEvidencePathRepository(ISqlConnectionFactory connectionFactory)
    : ISecurityEvidencePathRepository
{
    public async Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
        Guid tenantId,
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT PathId, TenantId, WorkspaceId, ProjectId, SnapshotId, PathKind, PathConfidenceBand,
                                  CanonicalHopHashSha256, WeakestHopOrdinal, WeakestHopReason, CrownJewelAssertionId,
                                  CreatedUtc, UpdatedUtc
                           FROM dbo.SecurityEvidencePaths
                           WHERE TenantId = @TenantId AND PathId = @PathId;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        PathRow? row = await conn.QuerySingleOrDefaultAsync<PathRow>(
            new CommandDefinition(sql, new { TenantId = tenantId, PathId = pathId }, cancellationToken: cancellationToken));

        return row is null ? null : MapPath(row);
    }

    public async Task<SecurityEvidencePathRecord?> TryGetByIdInScopeAsync(
        ProjectScopeKey scope,
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT PathId, TenantId, WorkspaceId, ProjectId, SnapshotId, PathKind, PathConfidenceBand,
                                  CanonicalHopHashSha256, WeakestHopOrdinal, WeakestHopReason, CrownJewelAssertionId,
                                  CreatedUtc, UpdatedUtc
                           FROM dbo.SecurityEvidencePaths
                           WHERE TenantId = @TenantId
                             AND WorkspaceId = @WorkspaceId
                             AND ProjectId = @ProjectId
                             AND PathId = @PathId;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        PathRow? row = await conn.QuerySingleOrDefaultAsync<PathRow>(
            new CommandDefinition(
                sql,
                new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, PathId = pathId },
                cancellationToken: cancellationToken));

        return row is null ? null : MapPath(row);
    }

    public async Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(
        Guid tenantId,
        Guid snapshotId,
        byte[] canonicalHopHashSha256,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(canonicalHopHashSha256);

        const string sql = """
                           SELECT PathId, TenantId, WorkspaceId, ProjectId, SnapshotId, PathKind, PathConfidenceBand,
                                  CanonicalHopHashSha256, WeakestHopOrdinal, WeakestHopReason, CrownJewelAssertionId,
                                  CreatedUtc, UpdatedUtc
                           FROM dbo.SecurityEvidencePaths
                           WHERE TenantId = @TenantId
                             AND SnapshotId = @SnapshotId
                             AND CanonicalHopHashSha256 = @CanonicalHopHashSha256;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        PathRow? row = await conn.QuerySingleOrDefaultAsync<PathRow>(
            new CommandDefinition(
                sql,
                new
                {
                    TenantId = tenantId,
                    SnapshotId = snapshotId,
                    CanonicalHopHashSha256 = canonicalHopHashSha256,
                },
                cancellationToken: cancellationToken));

        return row is null ? null : MapPath(row);
    }

    public async Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(
        Guid tenantId,
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT HopRowId, PathId, TenantId, HopOrdinal, FromNodeId, ToNodeId, EdgeType,
                                  ProvenanceKind, HopConfidenceBand, InferenceSource, EvidenceReference, CloudResourceId
                           FROM dbo.SecurityEvidencePathHops
                           WHERE TenantId = @TenantId AND PathId = @PathId
                           ORDER BY HopOrdinal;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<HopRow> rows = await conn.QueryAsync<HopRow>(
            new CommandDefinition(sql, new { TenantId = tenantId, PathId = pathId }, cancellationToken: cancellationToken));

        return rows.Select(MapHop).ToList();
    }

    public async Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathInScopeAsync(
        ProjectScopeKey scope,
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT h.HopRowId, h.PathId, h.TenantId, h.HopOrdinal, h.FromNodeId, h.ToNodeId, h.EdgeType,
                                  h.ProvenanceKind, h.HopConfidenceBand, h.InferenceSource, h.EvidenceReference, h.CloudResourceId
                           FROM dbo.SecurityEvidencePathHops h
                           INNER JOIN dbo.SecurityEvidencePaths p
                               ON p.TenantId = h.TenantId AND p.PathId = h.PathId
                           WHERE h.TenantId = @TenantId
                             AND h.PathId = @PathId
                             AND p.WorkspaceId = @WorkspaceId
                             AND p.ProjectId = @ProjectId
                           ORDER BY h.HopOrdinal;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IEnumerable<HopRow> rows = await conn.QueryAsync<HopRow>(
            new CommandDefinition(
                sql,
                new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, PathId = pathId },
                cancellationToken: cancellationToken));

        return rows.Select(MapHop).ToList();
    }

    public async Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
        SecurityEvidencePathRecord pathHeader,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<SecurityEvidencePathInsertResult> result = await InsertBatchIfNotExistsAsync(
            [new(pathHeader, hops)], cancellationToken);
        return result[0];
    }

    private static Guid? NormalizeOptionalListFilterGuid(Guid? value) =>
        value is Guid guid && guid == Guid.Empty ? null : value;

    public async Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        SecurityEvidencePathListFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        (int safePage, int safePageSize) = PaginationDefaults.Normalize(page, pageSize);
        int skip = PaginationDefaults.ToSkip(safePage, safePageSize);
        Guid? snapshotId = NormalizeOptionalListFilterGuid(filter.SnapshotId);
        Guid? cloudResourceId = NormalizeOptionalListFilterGuid(filter.CloudResourceId);

        const string whereClause = """
                                   WHERE p.TenantId = @TenantId
                                     AND p.WorkspaceId = @WorkspaceId
                                     AND p.ProjectId = @ProjectId
                                     AND (@SnapshotId IS NULL OR p.SnapshotId = @SnapshotId)
                                     AND (@PathKind IS NULL OR p.PathKind = @PathKind)
                                     AND (@ConfidenceBand IS NULL OR p.PathConfidenceBand = @ConfidenceBand)
                                     AND (
                                           @CloudResourceId IS NULL
                                           OR EXISTS (
                                               SELECT 1
                                               FROM dbo.OperationalSecurityFindings f
                                               WHERE f.TenantId = p.TenantId
                                                 AND f.PathId = p.PathId
                                                 AND f.CloudResourceId = @CloudResourceId
                                           )
                                           OR EXISTS (
                                               SELECT 1
                                               FROM dbo.SecurityEvidencePathHops h
                                               WHERE h.TenantId = p.TenantId
                                                 AND h.PathId = p.PathId
                                                 AND h.CloudResourceId = @CloudResourceId
                                           )
                                         )
                                   """;

        string countSql = $"""
                           SELECT COUNT(1)
                           FROM dbo.SecurityEvidencePaths p
                           {whereClause};
                           """;

        string listSql = $"""
                          SELECT p.PathId, p.TenantId, p.WorkspaceId, p.ProjectId, p.SnapshotId, p.PathKind, p.PathConfidenceBand,
                                 p.CanonicalHopHashSha256, p.WeakestHopOrdinal, p.WeakestHopReason, p.CrownJewelAssertionId,
                                 p.CreatedUtc, p.UpdatedUtc
                          FROM dbo.SecurityEvidencePaths p
                          {whereClause}
                          ORDER BY p.CreatedUtc DESC, p.PathId
                          OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY;
                          """;

        object parameters = new
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            SnapshotId = snapshotId,
            PathKind = filter.PathKind.HasValue ? (int?)filter.PathKind.Value : null,
            ConfidenceBand = filter.ConfidenceBand.HasValue ? (int?)filter.ConfidenceBand.Value : null,
            CloudResourceId = cloudResourceId,
            Skip = skip,
            PageSize = safePageSize,
        };

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        int totalCount = await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));

        IEnumerable<PathRow> rows = await conn.QueryAsync<PathRow>(
            new CommandDefinition(listSql, parameters, cancellationToken: cancellationToken));

        IReadOnlyList<SecurityEvidencePathRecord> items = rows.Select(MapPath).ToList();

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
        ProjectSnapshotScopeKey scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        const string sql = """
                           SELECT PathId, TenantId, WorkspaceId, ProjectId, SnapshotId, PathKind, PathConfidenceBand,
                                  CanonicalHopHashSha256, WeakestHopOrdinal, WeakestHopReason, CrownJewelAssertionId,
                                  CreatedUtc, UpdatedUtc
                           FROM dbo.SecurityEvidencePaths
                           WHERE TenantId = @TenantId
                             AND WorkspaceId = @WorkspaceId
                             AND ProjectId = @ProjectId
                             AND SnapshotId = @SnapshotId
                           ORDER BY CreatedUtc, PathId;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<PathRow> rows = await conn.QueryAsync<PathRow>(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    scope.ProjectId,
                    scope.SnapshotId,
                },
                cancellationToken: cancellationToken));

        return rows.Select(MapPath).ToList();
    }

    private static SecurityEvidencePathRecord MapPath(PathRow row) =>
        new()
        {
            PathId = row.PathId,
            TenantId = row.TenantId,
            WorkspaceId = row.WorkspaceId,
            ProjectId = row.ProjectId,
            SnapshotId = row.SnapshotId,
            PathKind = SecurityEvidenceSqlEnum.RequireOrdinal<PathKind>(row.PathKind, nameof(row.PathKind)),
            PathConfidenceBand = SecurityEvidenceSqlEnum.RequireOrdinal<PathConfidenceBand>(row.PathConfidenceBand, nameof(row.PathConfidenceBand)),
            CanonicalHopHashSha256 = row.CanonicalHopHashSha256,
            WeakestHopOrdinal = row.WeakestHopOrdinal,
            WeakestHopReason = row.WeakestHopReason,
            CrownJewelAssertionId = row.CrownJewelAssertionId,
            CreatedUtc = row.CreatedUtc,
            UpdatedUtc = row.UpdatedUtc,
        };

    private static SecurityEvidencePathHopRecord MapHop(HopRow row) =>
        new()
        {
            HopRowId = row.HopRowId,
            PathId = row.PathId,
            TenantId = row.TenantId,
            HopOrdinal = row.HopOrdinal,
            FromNodeId = row.FromNodeId,
            ToNodeId = row.ToNodeId,
            EdgeType = row.EdgeType,
            ProvenanceKind = SecurityEvidenceSqlEnum.RequireOrdinal<ProvenanceKind>(row.ProvenanceKind, nameof(row.ProvenanceKind)),
            HopConfidenceBand = SecurityEvidenceSqlEnum.RequireOrdinal<PathConfidenceBand>(row.HopConfidenceBand, nameof(row.HopConfidenceBand)),
            InferenceSource = row.InferenceSource,
            EvidenceReference = row.EvidenceReference,
            CloudResourceId = row.CloudResourceId,
        };

    private sealed class PathRow
    {
        public Guid PathId
        {
            get;
            init;
        }

        public Guid TenantId
        {
            get;
            init;
        }

        public Guid WorkspaceId
        {
            get;
            init;
        }

        public Guid ProjectId
        {
            get;
            init;
        }

        public Guid SnapshotId
        {
            get;
            init;
        }

        public int? PathKind
        {
            get;
            init;
        }

        public int? PathConfidenceBand
        {
            get;
            init;
        }

        public byte[] CanonicalHopHashSha256
        {
            get;
            init;
        } = [];

        public int WeakestHopOrdinal
        {
            get;
            init;
        }

        public string WeakestHopReason
        {
            get;
            init;
        } = string.Empty;

        public Guid? CrownJewelAssertionId
        {
            get;
            init;
        }

        public DateTime CreatedUtc
        {
            get;
            init;
        }

        public DateTime UpdatedUtc
        {
            get;
            init;
        }
    }

    private sealed class HopRow
    {
        public Guid HopRowId
        {
            get;
            init;
        }

        public Guid PathId
        {
            get;
            init;
        }

        public Guid TenantId
        {
            get;
            init;
        }

        public int HopOrdinal
        {
            get;
            init;
        }

        public string FromNodeId
        {
            get;
            init;
        } = string.Empty;

        public string ToNodeId
        {
            get;
            init;
        } = string.Empty;

        public string EdgeType
        {
            get;
            init;
        } = string.Empty;

        public int? ProvenanceKind
        {
            get;
            init;
        }

        public int? HopConfidenceBand
        {
            get;
            init;
        }

        public string? InferenceSource
        {
            get;
            init;
        }

        public string EvidenceReference
        {
            get;
            init;
        } = string.Empty;

        public Guid? CloudResourceId
        {
            get;
            init;
        }
    }
}
