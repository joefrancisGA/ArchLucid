using System.Data;

using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Serialization;
using ArchLucid.Persistence.Transactions;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Data.Repositories;

public sealed partial class SqlRiskExceptionRepository
{
    public async Task CreateAsync(
        RiskExceptionRecord record,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(record);
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        const string sql = """
                           INSERT INTO dbo.RiskExceptions
                           (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId, RunId, ManifestId,
                            OwnerUserId, Rationale, EvidenceRef, ExpiresAtUtc, Status, CreatedAtUtc, CreatedByUserId)
                           VALUES
                           (@RiskExceptionId, @TenantId, @WorkspaceId, @ProjectId, @FindingId, @RunId, @ManifestId,
                            @OwnerUserId, @Rationale, @EvidenceRef, @ExpiresAtUtc, @Status, @CreatedAtUtc, @CreatedByUserId);
                           """;

        object args = new
        {
            record.RiskExceptionId,
            record.TenantId,
            record.WorkspaceId,
            record.ProjectId,
            record.FindingId,
            record.RunId,
            record.ManifestId,
            record.OwnerUserId,
            record.Rationale,
            record.EvidenceRef,
            ExpiresAtUtc = record.ExpiresAtUtc.UtcDateTime,
            Status = record.Status.ToString(),
            CreatedAtUtc = record.CreatedAtUtc.UtcDateTime,
            record.CreatedByUserId,
        };

        if (connection is not null)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(sql, args, transaction, cancellationToken: cancellationToken));
            return;
        }

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await owned.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: cancellationToken));
    }

    public async Task<RiskExceptionRecord?> GetByIdAsync(Guid tenantId, Guid riskExceptionId, CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId, RunId, ManifestId,
                                  OwnerUserId, Rationale, EvidenceRef, ExpiresAtUtc, Status, CreatedAtUtc, CreatedByUserId,
                                  RevokedAtUtc, RevokedByUserId
                           FROM dbo.RiskExceptions
                           WHERE TenantId = @TenantId AND RiskExceptionId = @RiskExceptionId;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        RiskExceptionRow? row = await conn.QuerySingleOrDefaultAsync<RiskExceptionRow>(
            new CommandDefinition(sql, new { TenantId = tenantId, RiskExceptionId = riskExceptionId }, cancellationToken: cancellationToken));

        return row is null ? null : Map(row);
    }

    public async Task<RiskExceptionRecord?> GetActiveForScopeFindingAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string findingId,
        DateTimeOffset asOfUtc,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(findingId))
            throw new ArgumentException("Finding id is required.", nameof(findingId));

        const string sql = """
                           SELECT TOP 1 RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId, RunId, ManifestId,
                                  OwnerUserId, Rationale, EvidenceRef, ExpiresAtUtc, Status, CreatedAtUtc, CreatedByUserId,
                                  RevokedAtUtc, RevokedByUserId
                           FROM dbo.RiskExceptions
                           WHERE TenantId = @TenantId
                             AND WorkspaceId = @WorkspaceId
                             AND ProjectId = @ProjectId
                             AND FindingId = @FindingId
                             AND Status = N'Active'
                             AND ExpiresAtUtc > @AsOfUtc
                           ORDER BY ExpiresAtUtc DESC;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        RiskExceptionRow? row = await conn.QuerySingleOrDefaultAsync<RiskExceptionRow>(
            new CommandDefinition(
                sql,
                new
                {
                    TenantId = tenantId,
                    WorkspaceId = workspaceId,
                    ProjectId = projectId,
                    FindingId = findingId.Trim(),
                    AsOfUtc = asOfUtc.UtcDateTime,
                },
                cancellationToken: cancellationToken));

        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<RiskExceptionRecord>> ListActiveForTenantAsync(
        Guid tenantId,
        Guid? projectId,
        CancellationToken cancellationToken = default)
    {
        string sql = """
                     SELECT RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId, RunId, ManifestId,
                            OwnerUserId, Rationale, EvidenceRef, ExpiresAtUtc, Status, CreatedAtUtc, CreatedByUserId,
                            RevokedAtUtc, RevokedByUserId
                     FROM dbo.RiskExceptions
                     WHERE TenantId = @TenantId AND Status = N'Active'
                     """;

        if (projectId.HasValue)
            sql += " AND ProjectId = @ProjectId";

        sql += " ORDER BY ExpiresAtUtc ASC;";

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<RiskExceptionRow> rows = await conn.QueryAsync<RiskExceptionRow>(
            new CommandDefinition(sql, new { TenantId = tenantId, ProjectId = projectId }, cancellationToken: cancellationToken));

        return rows.Select(Map).ToList();
    }

    private static RiskExceptionRecord Map(RiskExceptionRow row)
    {
        RiskExceptionStatus status = DefinedEnum.Parse<RiskExceptionStatus>(row.Status, ignoreCase: true);

        return new RiskExceptionRecord
        {
            RiskExceptionId = row.RiskExceptionId,
            TenantId = row.TenantId,
            WorkspaceId = row.WorkspaceId,
            ProjectId = row.ProjectId,
            FindingId = row.FindingId,
            RunId = row.RunId,
            ManifestId = row.ManifestId,
            OwnerUserId = row.OwnerUserId,
            Rationale = row.Rationale,
            EvidenceRef = row.EvidenceRef,
            ExpiresAtUtc = new DateTimeOffset(DateTime.SpecifyKind(row.ExpiresAtUtc, DateTimeKind.Utc)),
            Status = status,
            CreatedAtUtc = new DateTimeOffset(DateTime.SpecifyKind(row.CreatedAtUtc, DateTimeKind.Utc)),
            CreatedByUserId = row.CreatedByUserId,
            RevokedAtUtc = row.RevokedAtUtc is null
                ? null
                : new DateTimeOffset(DateTime.SpecifyKind(row.RevokedAtUtc.Value, DateTimeKind.Utc)),
            RevokedByUserId = row.RevokedByUserId,
        };
    }

    private sealed class RiskExceptionRow
    {
        public Guid RiskExceptionId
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

        public string FindingId
        {
            get;
            init;
        } = string.Empty;

        public Guid? RunId
        {
            get;
            init;
        }

        public Guid? ManifestId
        {
            get;
            init;
        }

        public string OwnerUserId
        {
            get;
            init;
        } = string.Empty;

        public string Rationale
        {
            get;
            init;
        } = string.Empty;

        public string? EvidenceRef
        {
            get;
            init;
        }

        public DateTime ExpiresAtUtc
        {
            get;
            init;
        }

        public string Status
        {
            get;
            init;
        } = string.Empty;

        public DateTime CreatedAtUtc
        {
            get;
            init;
        }

        public string CreatedByUserId
        {
            get;
            init;
        } = string.Empty;

        public DateTime? RevokedAtUtc
        {
            get;
            init;
        }

        public string? RevokedByUserId
        {
            get;
            init;
        }
    }
}
