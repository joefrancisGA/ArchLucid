using System.Diagnostics.CodeAnalysis;

using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Persistence.Governance;

/// <summary>
///     SQL Server implementation of <see cref="IPolicyPackAssignmentRepository" /> using Dapper against
///     <c>dbo.PolicyPackAssignments</c>.
/// </summary>
/// <remarks>
///     <para>
///         <strong>List semantics:</strong> Returns tenant-wide rows, workspace rows matching the caller's workspace id,
///         and project rows
///         matching both workspace and project id. Aligns with <see cref="InMemoryPolicyPackAssignmentRepository" /> and
///         <see cref="EffectiveGovernanceResolver" /> filtering.
///     </para>
///     <para>
///         <strong>Callers:</strong> <see cref="PolicyPackResolver" /> and <see cref="EffectiveGovernanceResolver" /> via
///         DI;
///         assignment writes from <c>PolicyPackManagementService</c>.
///     </para>
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "SQL-dependent repository; requires live SQL Server for integration testing.")]
public sealed class DapperPolicyPackAssignmentRepository(
    ISqlConnectionFactory connectionFactory,
    IGovernanceResolutionReadConnectionFactory governanceResolutionReadConnectionFactory,
    ILogger<DapperPolicyPackAssignmentRepository> logger)
    : IPolicyPackAssignmentRepository
{
    /// <inheritdoc />
    /// <remarks>Inserts all columns including <c>ScopeLevel</c> and <c>IsPinned</c> (Change 46 schema).</remarks>
    public async Task CreateAsync(PolicyPackAssignment assignment, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        const string sql = """
                           INSERT INTO dbo.PolicyPackAssignments
                           (
                               AssignmentId, TenantId, WorkspaceId, ProjectId,
                               PolicyPackId, PolicyPackVersion, IsEnabled, ScopeLevel, IsPinned, IsOrganizationRequired,
                               AssignedUtc, ArchivedUtc,
                               BlockCommitOnCritical, BlockCommitMinimumSeverity
                           )
                           VALUES
                           (
                               @AssignmentId, @TenantId, @WorkspaceId, @ProjectId,
                               @PolicyPackId, @PolicyPackVersion, @IsEnabled, @ScopeLevel, @IsPinned, @IsOrganizationRequired,
                               @AssignedUtc, @ArchivedUtc,
                               @BlockCommitOnCritical, @BlockCommitMinimumSeverity
                           );
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(sql, assignment, cancellationToken: ct));

        logger.LogInformationPolicyPackAssignmentAssigned(assignment.PolicyPackId, assignment.TenantId,
            assignment.WorkspaceId);
    }

    /// <inheritdoc />
    /// <remarks>Updates mutable assignment flags (<c>IsEnabled</c>, <c>IsOrganizationRequired</c>).</remarks>
    public async Task UpdateAsync(PolicyPackAssignment assignment, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        const string sql = """
                           UPDATE dbo.PolicyPackAssignments
                           SET IsEnabled = @IsEnabled,
                               IsOrganizationRequired = @IsOrganizationRequired
                           WHERE AssignmentId = @AssignmentId
                             AND TenantId = @TenantId
                             AND WorkspaceId = @WorkspaceId
                             AND ProjectId = @ProjectId;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(sql, assignment, cancellationToken: ct));
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Does not filter <c>IsEnabled</c> in SQL—callers filter so disabled rows can be listed by future admin APIs if
    ///     needed.
    ///     Ordered by <c>AssignedUtc DESC</c> for stable “newest first” UX.
    /// </remarks>
    public async Task<IReadOnlyList<PolicyPackAssignment>> ListByScopeAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        CancellationToken ct)
    {
        CommandDefinition command = BuildListByScopeCommand(tenantId, workspaceId, projectId, ct);
        await using SqlConnection connection =
            await governanceResolutionReadConnectionFactory.CreateOpenConnectionAsync(ct);
        IEnumerable<PolicyPackAssignment> rows = await connection.QueryAsync<PolicyPackAssignment>(command);
        return rows.ToList();
    }

    internal static CommandDefinition BuildListByScopeCommand(
        Guid tenantId, Guid workspaceId, Guid projectId, CancellationToken ct)
    {
        const string sql = """
                           SELECT
                               AssignmentId, TenantId, WorkspaceId, ProjectId,
                               PolicyPackId, PolicyPackVersion, IsEnabled, ScopeLevel, IsPinned, IsOrganizationRequired,
                               AssignedUtc, ArchivedUtc,
                               BlockCommitOnCritical, BlockCommitMinimumSeverity
                           FROM dbo.PolicyPackAssignments WITH (NOLOCK)
                           WHERE TenantId = @TenantId
                             AND ArchivedUtc IS NULL
                             AND (
                                   (ScopeLevel = N'Tenant')
                                OR (ScopeLevel = N'Workspace' AND WorkspaceId = @WorkspaceId)
                                OR (ScopeLevel = N'Project' AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId)
                             )
                           ORDER BY AssignedUtc DESC, AssignmentId DESC;
                           """;

        return new CommandDefinition(
            sql,
            new { TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = projectId },
            cancellationToken: ct);
    }

    /// <inheritdoc />
    public async Task<PolicyPackAssignment?> GetByTenantAndAssignmentIdAsync(Guid tenantId, Guid assignmentId,
        CancellationToken ct)
    {
        const string sql = """
                           SELECT TOP 1
                               AssignmentId, TenantId, WorkspaceId, ProjectId,
                               PolicyPackId, PolicyPackVersion, IsEnabled, ScopeLevel, IsPinned, IsOrganizationRequired,
                               AssignedUtc, ArchivedUtc,
                               BlockCommitOnCritical, BlockCommitMinimumSeverity
                           FROM dbo.PolicyPackAssignments
                           WHERE TenantId = @TenantId
                             AND AssignmentId = @AssignmentId;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        PolicyPackAssignment? row = await connection.QuerySingleOrDefaultAsync<PolicyPackAssignment>(
            new CommandDefinition(sql, new { TenantId = tenantId, AssignmentId = assignmentId },
                cancellationToken: ct));

        return row;
    }

    /// <inheritdoc />
    public async Task<bool> ArchiveAsync(Guid tenantId, Guid assignmentId, CancellationToken ct)
    {
        const string sql = """
                           UPDATE dbo.PolicyPackAssignments
                           SET ArchivedUtc = SYSUTCDATETIME()
                           OUTPUT deleted.PolicyPackId, deleted.TenantId, deleted.WorkspaceId
                           WHERE AssignmentId = @AssignmentId
                             AND TenantId = @TenantId
                             AND ArchivedUtc IS NULL;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        IReadOnlyList<(Guid PolicyPackId, Guid TenantId, Guid WorkspaceId)> archived =
            (await connection
                .QueryAsync<(Guid PolicyPackId, Guid TenantId, Guid WorkspaceId)>(
                    new CommandDefinition(sql, new { AssignmentId = assignmentId, TenantId = tenantId },
                        cancellationToken: ct))).AsList();

        if (archived.Count == 0)
            return false;

        (Guid policyPackId, Guid tid, Guid workspaceId) = archived[0];

        logger.LogInformationPolicyPackAssignmentUnassigned(policyPackId, tid, workspaceId);

        return true;
    }
}
