using System.Collections.Frozen;

using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tenancy;

/// <summary>
///     Hard-deletes tenant-scoped <c>dbo</c> rows in dependency-safe order. <c>dbo.AuditEvents</c> is skipped unless
///     <see cref="TenantHardPurgeOptions.DeleteTenantScopedAuditEvents" /> is enabled (offboarding).
/// </summary>
[TenantScopeExempt(TenantScopeExemptReason.Operational, "Tenant hard purge uses platform lifecycle identity and dynamic delete SQL within the target catalog.")]
public sealed partial class SqlTenantHardPurgeService(ITenantSqlConnectionFactory connectionFactory) : ITenantHardPurgeService
{
    /// <summary>
    ///     Qualified <c>dbo.*</c> names deleted in <see cref="DeleteTenantScopedTablesAsync" /> after dependency-ordered
    ///     purges. Kept as a frozen allowlist so table identifiers are never taken from external input.
    /// </summary>
    private static readonly FrozenSet<string> AllowedTenantScopedPurgeTables =
        new[]
        {
            "dbo.UsageEvents", "dbo.TenantExecDigestPreferences", "dbo.SentEmails", "dbo.BillingSubscriptionStateHistory", "dbo.BillingSubscriptions",
            "dbo.TenantTrialSeatOccupants", "dbo.IntegrationEventOutbox", "dbo.AzureDevOpsThreadCreateClaims", "dbo.OutboundWebhookDispatchClaims", "dbo.ArchitectureRunIdempotency", "dbo.CommitRunIdempotency", "dbo.ProvenanceSnapshots",
            "dbo.ConversationThreads", "dbo.RecommendationRecords", "dbo.RecommendationLearningProfiles", "dbo.AdvisoryScanSchedules",
            "dbo.AdvisoryScanExecutions", "dbo.ArchitectureDigests", "dbo.DigestSubscriptions", "dbo.DigestDeliveryAttempts", "dbo.AlertRules",
            "dbo.AlertRecords", "dbo.AlertRoutingSubscriptions", "dbo.AlertDeliveryAttempts", "dbo.CompositeAlertRules", "dbo.PolicyPacks",
            "dbo.PolicyPackAssignments", "dbo.PolicyPackChangeLog", "dbo.ProductLearningPilotSignals", "dbo.ProductLearningImprovementPlans",
            "dbo.ProjectRoleAssignments",
            "dbo.ProductLearningImprovementThemes"
        }.ToFrozenSet(StringComparer.Ordinal);

    private readonly ITenantSqlConnectionFactory _connectionFactory =
        connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));

    /// <summary>
    ///     Builds the parameterized DELETE statement for a tenant-scoped purge table. Exposed to
    ///     <c>ArchLucid.Persistence.Tests</c> via <c>InternalsVisibleTo</c>.
    /// </summary>
    /// <param name="table">A value from <see cref="AllowedTenantScopedPurgeTables" /> (e.g. <c>dbo.UsageEvents</c>).</param>
    /// <exception cref="InvalidOperationException">When <paramref name="table" /> is not allowlisted.</exception>
    internal static string BuildPurgeSql(string table)
    {
        ArgumentNullException.ThrowIfNull(table);
        return !AllowedTenantScopedPurgeTables.Contains(table) ? throw new InvalidOperationException($"Table '{table}' is not in the approved tenant-scoped purge list.") : $"DELETE TOP (@Cap) FROM {table} WHERE TenantId = @TenantId";
    }

    /// <inheritdoc />
    public async Task<TenantHardPurgeResult> PurgeTenantAsync(
        Guid tenantId,
        TenantHardPurgeOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (tenantId == Guid.Empty)
            throw new ArgumentException("A tenant must be selected before hard purge.", nameof(tenantId));

        cancellationToken.ThrowIfCancellationRequested();
        using IDisposable boundary = AmbientScopeContext.Push(new ScopeContext { TenantId = tenantId });

        Dictionary<string, int> counts = new(StringComparer.Ordinal);
        int totalDeleted = 0;

        await using SqlConnection connection =
            await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        if (options.DryRun)
        {
            await AccumulateDryRunCountsAsync(connection, tenantId, options, counts, cancellationToken);

            return new TenantHardPurgeResult { RowsDeleted = 0, RowCountsByTable = counts };
        }

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.AgentExecutionTraces WHERE TaskId IN (SELECT TaskId FROM dbo.AgentTasks WHERE TRY_CAST(RunId AS UNIQUEIDENTIFIER) IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId))",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "AgentExecutionTraces",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.AgentResults WHERE TaskId IN (SELECT TaskId FROM dbo.AgentTasks WHERE TRY_CAST(RunId AS UNIQUEIDENTIFIER) IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId))",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "AgentResults",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.AgentTasks WHERE TRY_CAST(RunId AS UNIQUEIDENTIFIER) IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId)",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "AgentTasks",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.ArtifactBundles WHERE TenantId = @TenantId",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "ArtifactBundles",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.GoldenManifests WHERE TenantId = @TenantId",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "GoldenManifests",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.AuthorityFindingsReviewDrafts WHERE TenantId = @TenantId",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "AuthorityFindingsReviewDrafts",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.FindingsSnapshots WHERE RunId IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId)",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "FindingsSnapshots",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.GraphSnapshots WHERE RunId IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId)",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "GraphSnapshots",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.ContextSnapshots WHERE RunId IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId)",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "ContextSnapshots",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.DecisioningTraces WHERE RunId IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId)",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "DecisioningTraces",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            """
            DELETE TOP (@Cap) FROM dbo.ComparisonRecords
            WHERE TRY_CAST(LeftRunId AS UNIQUEIDENTIFIER) IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId)
               OR TRY_CAST(RightRunId AS UNIQUEIDENTIFIER) IN (SELECT RunId FROM dbo.Runs WHERE TenantId = @TenantId);
            """,
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "ComparisonRecords",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.Runs WHERE TenantId = @TenantId",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "Runs",
            cancellationToken);

        totalDeleted += await DeleteProductLearningPlanChildrenAsync(
            connection,
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            cancellationToken);

        totalDeleted += await DeleteTenantScopedTablesAsync(
            connection,
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.TenantLifecycleTransitions WHERE TenantId = @TenantId",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "TenantLifecycleTransitions",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.Projects WHERE TenantId = @TenantId",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "Projects",
            cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.TenantWorkspaces WHERE TenantId = @TenantId",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "TenantWorkspaces",
            cancellationToken);

        if (await TableExistsAsync(connection, "dbo.FirstTenantFunnelEvents", cancellationToken))
            totalDeleted += await DeleteLoopAsync(
                connection,
                "DELETE TOP (@Cap) FROM dbo.FirstTenantFunnelEvents WHERE TenantId = @TenantId",
                tenantId,
                options.MaxRowsPerStatement,
                counts,
                "FirstTenantFunnelEvents",
                cancellationToken);

        if (options.DeleteTenantScopedAuditEvents && await TableExistsAsync(connection, "dbo.AuditEvents", cancellationToken))
            totalDeleted += await DeleteLoopAsync(
                connection,
                "DELETE TOP (@Cap) FROM dbo.AuditEvents WHERE TenantId = @TenantId",
                tenantId,
                options.MaxRowsPerStatement,
                counts,
                "AuditEvents",
                cancellationToken);

        totalDeleted += await DeleteLoopAsync(
            connection,
            "DELETE TOP (@Cap) FROM dbo.Tenants WHERE Id = @TenantId",
            tenantId,
            options.MaxRowsPerStatement,
            counts,
            "Tenants",
            cancellationToken);

        return new TenantHardPurgeResult { RowsDeleted = totalDeleted, RowCountsByTable = counts };
    }
}
