using System.Data;
using System.Diagnostics.CodeAnalysis;

using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Governance;

/// <summary>
///     SQL Server persistence for <see cref="PolicyPackVersion" /> rows (<c>dbo.PolicyPackVersions</c>).
/// </summary>
/// <remarks>
///     Version column is quoted as <c>[Version]</c> in T-SQL. Used by publish, assign preflight (
///     <c>PolicyPacksAppService.TryAssignAsync</c>),
///     and <c>PolicyPacksController.ListVersions</c>.
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "SQL-dependent repository; requires live SQL Server for integration testing.")]
public sealed class DapperPolicyPackVersionRepository(
    ISqlConnectionFactory connectionFactory,
    IGovernanceResolutionReadConnectionFactory governanceResolutionReadConnectionFactory,
    IScopeContextProvider scopeContextProvider)
    : IPolicyPackVersionRepository
{
    /// <inheritdoc />
    [TenantScopeExempt(
        TenantScopeExemptReason.Operational,
        "Denormalized scope lookup on PolicyPacks by PolicyPackId before version insert.")]
    public async Task CreateAsync(
        PolicyPackVersion version,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(version);

        const string sql = """
                           INSERT INTO dbo.PolicyPackVersions
                           (
                               PolicyPackVersionId, PolicyPackId, [Version], ContentJson, CreatedUtc, IsPublished,
                               TenantId, WorkspaceId, ProjectId)
                           VALUES
                           (@PolicyPackVersionId, @PolicyPackId, @Version, @ContentJson, @CreatedUtc, @IsPublished,
                            @TenantId, @WorkspaceId, @ProjectId);
                           """;

        (SqlConnection conn, bool ownsConnection) =
            await SqlExternalConnection.ResolveAsync(connectionFactory, connection, ct);

        try
        {
            ScopeContext scope = scopeContextProvider.GetCurrentScope();
            string scopeSql = $"""
                                    SELECT TenantId, WorkspaceId, ProjectId
                                    FROM dbo.PolicyPacks
                                    WHERE PolicyPackId = @PolicyPackId
                                    {PersistenceTenantScope.AndTripleWhere(scope)};
                                    """;

            PolicyPackScopeTriple? hdr = await conn.QuerySingleOrDefaultAsync<PolicyPackScopeTriple>(
                new CommandDefinition(
                    scopeSql,
                    new
                    {
                        version.PolicyPackId,
                        ScopeTenantId = scope.TenantId,
                        ScopeWorkspaceId = scope.WorkspaceId,
                        ScopeProjectId = scope.ProjectId
                    },
                    transaction,
                    cancellationToken: ct));

            if (hdr is null)
                throw new InvalidOperationException("dbo.PolicyPacks.PolicyPackId was not found: " + version.PolicyPackId + ".");

            await conn.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new
                    {
                        version.PolicyPackVersionId,
                        version.PolicyPackId,
                        version.Version,
                        version.ContentJson,
                        version.CreatedUtc,
                        version.IsPublished,
                        hdr.TenantId,
                        hdr.WorkspaceId,
                        hdr.ProjectId
                    },
                    transaction,
                    cancellationToken: ct));
        }
        finally
        {
            SqlExternalConnection.DisposeIfOwned(conn, ownsConnection);
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(PolicyPackVersion version, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(version);

        const string sql = """
                           UPDATE dbo.PolicyPackVersions
                           SET ContentJson = @ContentJson, IsPublished = @IsPublished
                           WHERE PolicyPackVersionId = @PolicyPackVersionId;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(sql, version, cancellationToken: ct));
    }

    /// <inheritdoc />
    /// <remarks>Case-insensitive match on stored version string; canonical stored casing is returned.</remarks>
    public async Task<PolicyPackVersion?> GetByPackAndVersionAsync(
        Guid policyPackId,
        string version,
        CancellationToken ct)
    {
        string versionKey = PolicyPackSemVerVersion.NormalizeLookupKey(version);

        const string sql = """
                           SELECT PolicyPackVersionId, PolicyPackId, [Version] AS Version, ContentJson, CreatedUtc, IsPublished
                           FROM dbo.PolicyPackVersions
                           WHERE PolicyPackId = @PolicyPackId;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        IReadOnlyList<PolicyPackVersion> rows = (await connection.QueryAsync<PolicyPackVersion>(
            new CommandDefinition(
                sql,
                new { PolicyPackId = policyPackId },
                cancellationToken: ct))).ToList();

        return rows.FirstOrDefault(row =>
            string.Equals(row.Version, versionKey, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    [TenantScopeExempt(
        TenantScopeExemptReason.Operational,
        "Denormalized scope lookup on PolicyPacks by PolicyPackId during published version upsert.")]
    public async Task<(PolicyPackVersion Version, string? PreviousContentJson)> UpsertPublishedVersionAsync(
        Guid policyPackId,
        string version,
        string contentJson,
        CancellationToken ct)
    {
        string versionKey = PolicyPackSemVerVersion.NormalizeLookupKey(version);

        const string selectSql = """
                                 SELECT PolicyPackVersionId, PolicyPackId, [Version] AS Version, ContentJson, CreatedUtc, IsPublished
                                 FROM dbo.PolicyPackVersions WITH (UPDLOCK, HOLDLOCK)
                                 WHERE PolicyPackId = @PolicyPackId;
                                 """;

        const string updateSql = """
                                 UPDATE dbo.PolicyPackVersions
                                 SET ContentJson = @ContentJson, IsPublished = @IsPublished
                                 WHERE PolicyPackVersionId = @PolicyPackVersionId;
                                 """;

        const string insertSql = """
                                 INSERT INTO dbo.PolicyPackVersions
                                 (
                                     PolicyPackVersionId, PolicyPackId, [Version], ContentJson, CreatedUtc, IsPublished,
                                     TenantId, WorkspaceId, ProjectId)
                                 VALUES
                                 (@PolicyPackVersionId, @PolicyPackId, @Version, @ContentJson, @CreatedUtc, @IsPublished,
                                  @TenantId, @WorkspaceId, @ProjectId);
                                 """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await using SqlTransaction transaction =
            (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        try
        {
            ScopeContext packLookupScope = scopeContextProvider.GetCurrentScope();
            string packScopeSql = $"""
                                        SELECT TenantId, WorkspaceId, ProjectId
                                        FROM dbo.PolicyPacks
                                        WHERE PolicyPackId = @PolicyPackId
                                        {PersistenceTenantScope.AndTripleWhere(packLookupScope)};
                                        """;

            PolicyPackScopeTriple? packScope = await connection.QuerySingleOrDefaultAsync<PolicyPackScopeTriple>(
                new CommandDefinition(
                    packScopeSql,
                    new
                    {
                        PolicyPackId = policyPackId,
                        ScopeTenantId = packLookupScope.TenantId,
                        ScopeWorkspaceId = packLookupScope.WorkspaceId,
                        ScopeProjectId = packLookupScope.ProjectId
                    },
                    transaction,
                    cancellationToken: ct));

            if (packScope is null)
                throw new InvalidOperationException("dbo.PolicyPacks.PolicyPackId was not found: " + policyPackId + ".");

            IReadOnlyList<PolicyPackVersion> existingRows = (await connection.QueryAsync<PolicyPackVersion>(
                new CommandDefinition(
                    selectSql,
                    new { PolicyPackId = policyPackId },
                    transaction,
                    cancellationToken: ct))).ToList();

            PolicyPackVersion? existing = existingRows.FirstOrDefault(row =>
                string.Equals(row.Version, versionKey, StringComparison.OrdinalIgnoreCase));

            if (existing is not null)
            {
                string previous = existing.ContentJson;
                existing.ContentJson = contentJson;
                existing.IsPublished = true;

                await connection.ExecuteAsync(
                    new CommandDefinition(updateSql, existing, transaction, cancellationToken: ct));

                await transaction.CommitAsync(ct);

                return (existing, previous);
            }

            PolicyPackVersion inserted = new()
            {
                PolicyPackVersionId = Guid.NewGuid(),
                PolicyPackId = policyPackId,
                Version = versionKey,
                ContentJson = contentJson,
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                IsPublished = true
            };

            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertSql,
                    new
                    {
                        inserted.PolicyPackVersionId,
                        inserted.PolicyPackId,
                        Version = versionKey,
                        inserted.ContentJson,
                        inserted.CreatedUtc,
                        inserted.IsPublished,
                        packScope.TenantId,
                        packScope.WorkspaceId,
                        packScope.ProjectId
                    },
                    transaction,
                    cancellationToken: ct));

            await transaction.CommitAsync(ct);

            return (inserted, null);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Omits version body on list (empty <c>ContentJson</c>) so large JSON is not loaded for every row.
    ///     Callers that need the body use <see cref="GetByPackAndVersionAsync" />.
    /// </remarks>
    public async Task<IReadOnlyList<PolicyPackVersion>> ListByPackAsync(Guid policyPackId, CancellationToken ct)
    {
        const string sql = """
                           SELECT TOP (@Take) PolicyPackVersionId, PolicyPackId, [Version] AS Version,
                                  CAST('' AS nvarchar(max)) AS ContentJson, CreatedUtc, IsPublished
                           FROM dbo.PolicyPackVersions WITH (NOLOCK)
                           WHERE PolicyPackId = @PolicyPackId
                           ORDER BY CreatedUtc DESC, PolicyPackVersionId DESC;
                           """;

        await using SqlConnection connection =
            await governanceResolutionReadConnectionFactory.CreateOpenConnectionAsync(ct);
        IEnumerable<PolicyPackVersion> rows = await connection.QueryAsync<PolicyPackVersion>(
            new CommandDefinition(
                sql, new { PolicyPackId = policyPackId, Take = IPolicyPackVersionRepository.ListByPackLimit },
                cancellationToken: ct));
        return rows.ToList();
    }

    /// <summary>Authoring scope duplicated onto <see cref="PolicyPackVersion"/> rows for SQL Server RLS.</summary>
    private sealed record PolicyPackScopeTriple(Guid TenantId, Guid WorkspaceId, Guid ProjectId);
}
