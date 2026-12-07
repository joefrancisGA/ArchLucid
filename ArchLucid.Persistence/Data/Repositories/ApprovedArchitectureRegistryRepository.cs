using System.Data;
using System.Diagnostics.CodeAnalysis;

using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Contracts.Serialization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Infrastructure;

using Dapper;

namespace ArchLucid.Persistence.Data.Repositories;

/// <inheritdoc cref="IApprovedArchitectureRegistryRepository" />
[ExcludeFromCodeCoverage(Justification = "SQL-dependent repository; requires live SQL Server for integration testing.")]
public sealed class ApprovedArchitectureRegistryRepository(IDbConnectionFactory connectionFactory)
    : IApprovedArchitectureRegistryRepository
{
    public async Task<bool> CreateAsync(
        ScopeContext scope,
        ApprovedArchitectureRegistryEntry entry,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(entry);
        PersistenceTenantScope.RequireScopedTenant(scope);

        const string sql = """
                           INSERT INTO dbo.ApprovedArchitectureRegistryEntries
                           (
                               EntryId,
                               TenantId,
                               WorkspaceId,
                               ProjectId,
                               DisplayName,
                               Summary,
                               TechnologyName,
                               Status,
                               CreatedUtc,
                               UpdatedUtc
                           )
                           SELECT @EntryId,
                               @TenantId,
                               @WorkspaceId,
                               @ProjectId,
                               @DisplayName,
                               @Summary,
                               @TechnologyName,
                               @Status,
                               @CreatedUtc,
                               @UpdatedUtc
                           WHERE NOT EXISTS (
                               SELECT 1 FROM dbo.ApprovedArchitectureRegistryEntries WITH (UPDLOCK, HOLDLOCK)
                               WHERE EntryId = @EntryId AND TenantId = @TenantId
                                 AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
                           );
                           """;

        using IDbConnection? ownedConnection = unitOfWork?.SupportsExternalTransaction == true
            ? null
            : await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IDbConnection connection = ownedConnection ?? unitOfWork!.Connection;

        DynamicParameters parameters = new(new
        {
            entry.EntryId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            entry.DisplayName,
            entry.Summary,
            entry.TechnologyName,
            Status = entry.Status.ToString(),
        });
        // Match the datetime2(7) columns so a replay returns the exact creation time.
        parameters.Add("CreatedUtc", entry.CreatedUtc, DbType.DateTime2, scale: 7);
        parameters.Add("UpdatedUtc", entry.UpdatedUtc, DbType.DateTime2, scale: 7);

        int affected = await connection.ExecuteAsync(new CommandDefinition(
            sql,
            parameters,
            transaction: ownedConnection is null ? unitOfWork!.Transaction : null,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<IReadOnlyList<ApprovedArchitectureRegistryEntry>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        PersistenceTenantScope.RequireScopedTenant(scope);

        string sql = $"""
                      SELECT
                          EntryId,
                          TenantId,
                          WorkspaceId,
                          ProjectId,
                          DisplayName,
                          Summary,
                          TechnologyName,
                          Status,
                          CreatedUtc,
                          UpdatedUtc
                      FROM dbo.ApprovedArchitectureRegistryEntries
                      WHERE 1 = 1{PersistenceTenantScope.AndTripleWhere(scope)}
                      ORDER BY CreatedUtc, EntryId;
                      """;

        using IDbConnection connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        DynamicParameters parameters = new();
        PersistenceTenantScope.AddScopeTripleIfNeeded(parameters, scope);

        IEnumerable<ApprovedArchitectureRegistryEntryRow> rows = await connection.QueryAsync<ApprovedArchitectureRegistryEntryRow>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        return rows.Select(ToEntry).ToList();
    }

    public async Task<ApprovedArchitectureRegistryEntry?> GetByEntryIdAsync(
        ScopeContext scope,
        Guid entryId,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        PersistenceTenantScope.RequireScopedTenant(scope);

        string sql = $"""
                      SELECT
                          EntryId,
                          TenantId,
                          WorkspaceId,
                          ProjectId,
                          DisplayName,
                          Summary,
                          TechnologyName,
                          Status,
                          CreatedUtc,
                          UpdatedUtc
                      FROM dbo.ApprovedArchitectureRegistryEntries
                      WHERE EntryId = @EntryId{PersistenceTenantScope.AndTripleWhere(scope)};
                      """;

        using IDbConnection? ownedConnection = unitOfWork?.SupportsExternalTransaction == true
            ? null
            : await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IDbConnection connection = ownedConnection ?? unitOfWork!.Connection;

        DynamicParameters parameters = new();
        parameters.Add("EntryId", entryId);
        PersistenceTenantScope.AddScopeTripleIfNeeded(parameters, scope);

        ApprovedArchitectureRegistryEntryRow? row = await connection.QueryFirstOrDefaultAsync<ApprovedArchitectureRegistryEntryRow>(
            new CommandDefinition(sql, parameters,
                transaction: ownedConnection is null ? unitOfWork!.Transaction : null,
                cancellationToken: cancellationToken));

        return row is null ? null : ToEntry(row);
    }

    public async Task<bool> RetireAsync(
        ScopeContext scope,
        Guid entryId,
        DateTime updatedUtc,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        PersistenceTenantScope.RequireScopedTenant(scope);

        string sql = $"""
                      UPDATE dbo.ApprovedArchitectureRegistryEntries
                      SET Status = @Status,
                          UpdatedUtc = @UpdatedUtc
                      WHERE EntryId = @EntryId AND Status <> @Status{PersistenceTenantScope.AndTripleWhere(scope)};
                      """;

        using IDbConnection? ownedConnection = unitOfWork?.SupportsExternalTransaction == true
            ? null
            : await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IDbConnection connection = ownedConnection ?? unitOfWork!.Connection;

        DynamicParameters parameters = new();
        parameters.Add("EntryId", entryId);
        parameters.Add("Status", ApprovedArchitectureRegistryEntryStatus.Retired.ToString());
        parameters.Add("UpdatedUtc", updatedUtc, DbType.DateTime2, scale: 7);
        PersistenceTenantScope.AddScopeTripleIfNeeded(parameters, scope);

        int affected = await connection.ExecuteAsync(new CommandDefinition(sql, parameters,
            transaction: ownedConnection is null ? unitOfWork!.Transaction : null,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    private static ApprovedArchitectureRegistryEntry ToEntry(ApprovedArchitectureRegistryEntryRow row) => new()
    {
        EntryId = row.EntryId,
        TenantId = row.TenantId,
        WorkspaceId = row.WorkspaceId,
        ProjectId = row.ProjectId,
        DisplayName = row.DisplayName,
        Summary = row.Summary,
        TechnologyName = row.TechnologyName,
        Status = DefinedEnum.Parse<ApprovedArchitectureRegistryEntryStatus>(row.Status),
        CreatedUtc = row.CreatedUtc,
        UpdatedUtc = row.UpdatedUtc,
    };
}
