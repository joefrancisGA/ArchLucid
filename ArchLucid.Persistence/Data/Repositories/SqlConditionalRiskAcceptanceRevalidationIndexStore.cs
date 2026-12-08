using System.Text.Json;

using System.Data;

using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Data.Repositories;

public sealed class SqlConditionalRiskAcceptanceRevalidationIndexStore(ISqlConnectionFactory connectionFactory)
    : IConditionalRiskAcceptanceRevalidationIndexStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task ReplaceProjectScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> bindings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(bindings);

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        await connection.ExecuteAsync(
            """
            DELETE FROM dbo.RiskExceptionConditionalRevalidationKeys
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId;
            DELETE FROM dbo.RiskExceptionConditionalRevalidationBindings
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId;
            """,
            new { scope.TenantId, scope.WorkspaceId, scope.ProjectId },
            transaction);

        foreach (ConditionalRiskAcceptanceRevalidationBindingRow binding in bindings)
        {
            if (binding.RiskExceptionId == Guid.Empty)
                continue;

            string surfacesJson = JsonSerializer.Serialize(binding.SurfaceTokens, JsonOptions);

            await connection.ExecuteAsync(
                """
                INSERT INTO dbo.RiskExceptionConditionalRevalidationBindings
                  (TenantId, WorkspaceId, ProjectId, RiskExceptionId, FindingId, ControlId, ResourceId,
                   SurfaceTokensJson, ExpiresAtUtc, PolicyRevision)
                VALUES (@TenantId, @WorkspaceId, @ProjectId, @RiskExceptionId, @FindingId, @ControlId, @ResourceId,
                        @SurfaceTokensJson, @ExpiresAtUtc, @PolicyRevision);
                """,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    scope.ProjectId,
                    binding.RiskExceptionId,
                    binding.FindingId,
                    binding.ControlId,
                    binding.ResourceId,
                    SurfaceTokensJson = surfacesJson,
                    binding.ExpiresAtUtc,
                    binding.PolicyRevision,
                },
                transaction);

            await InsertKeyAsync(connection, transaction, scope, binding.RiskExceptionId,
                ConditionalRiskAcceptanceRevalidationKeyKind.Finding, binding.FindingId);
            await InsertKeyAsync(connection, transaction, scope, binding.RiskExceptionId,
                ConditionalRiskAcceptanceRevalidationKeyKind.Control, binding.ControlId);
            await InsertKeyAsync(connection, transaction, scope, binding.RiskExceptionId,
                ConditionalRiskAcceptanceRevalidationKeyKind.Resource, binding.ResourceId.ToString("D"));

            foreach (string surface in binding.SurfaceTokens)
            {
                await InsertKeyAsync(connection, transaction, scope, binding.RiskExceptionId,
                    ConditionalRiskAcceptanceRevalidationKeyKind.Surface, surface);
            }
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>> ListBindingsAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<BindingRow> rows = await connection.QueryAsync<BindingRow>(
            """
            SELECT RiskExceptionId, FindingId, ControlId, ResourceId, SurfaceTokensJson, ExpiresAtUtc, PolicyRevision
            FROM dbo.RiskExceptionConditionalRevalidationBindings
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
            ORDER BY RiskExceptionId;
            """,
            new { scope.TenantId, scope.WorkspaceId, scope.ProjectId });

        List<ConditionalRiskAcceptanceRevalidationBindingRow> bindings = new();

        foreach (BindingRow row in rows)
        {
            string[] surfaces = JsonSerializer.Deserialize<string[]>(row.SurfaceTokensJson, JsonOptions) ?? [];

            bindings.Add(new ConditionalRiskAcceptanceRevalidationBindingRow(
                row.RiskExceptionId,
                row.FindingId,
                row.ControlId,
                row.ResourceId,
                surfaces,
                row.ExpiresAtUtc,
                row.PolicyRevision));
        }

        return bindings;
    }

    private static async Task InsertKeyAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        ProjectScopeKey scope,
        Guid riskExceptionId,
        ConditionalRiskAcceptanceRevalidationKeyKind kind,
        string keyValue)
    {
        if (string.IsNullOrWhiteSpace(keyValue))
            return;

        await connection.ExecuteAsync(
            """
            INSERT INTO dbo.RiskExceptionConditionalRevalidationKeys
              (TenantId, WorkspaceId, ProjectId, KeyKind, KeyValue, RiskExceptionId)
            VALUES (@TenantId, @WorkspaceId, @ProjectId, @KeyKind, @KeyValue, @RiskExceptionId);
            """,
            new
            {
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                KeyKind = (byte)kind,
                KeyValue = keyValue.Trim(),
                RiskExceptionId = riskExceptionId,
            },
            transaction);
    }

    private sealed class BindingRow
    {
        public Guid RiskExceptionId { get; init; }
        public string FindingId { get; init; } = string.Empty;
        public string ControlId { get; init; } = string.Empty;
        public Guid ResourceId { get; init; }
        public string SurfaceTokensJson { get; init; } = "[]";
        public DateTimeOffset ExpiresAtUtc { get; init; }
        public string PolicyRevision { get; init; } = string.Empty;
    }
}