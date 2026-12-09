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

    public async Task<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>> ListBindingsForTouchesAsync(
        ProjectScopeKey scope,
        IReadOnlyList<string> touchedFindingIds,
        IReadOnlyList<string> touchedControlIds,
        IReadOnlyList<string> touchedResourceIds,
        IReadOnlyList<string> touchedSurfaceTokens,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(touchedFindingIds);
        ArgumentNullException.ThrowIfNull(touchedControlIds);
        ArgumentNullException.ThrowIfNull(touchedResourceIds);
        ArgumentNullException.ThrowIfNull(touchedSurfaceTokens);

        string[] findings = NormalizeKeys(touchedFindingIds);
        string[] controls = NormalizeKeys(touchedControlIds);
        string[] resources = NormalizeKeys(touchedResourceIds);
        string[] surfaces = NormalizeKeys(touchedSurfaceTokens);

        if (findings.Length == 0 && controls.Length == 0 && resources.Length == 0 && surfaces.Length == 0)
            return [];

        List<string> touchPredicates = new();

        if (findings.Length > 0)
            touchPredicates.Add("(k.KeyKind = @FindingKind AND k.KeyValue IN @Findings)");

        if (controls.Length > 0)
            touchPredicates.Add("(k.KeyKind = @ControlKind AND k.KeyValue IN @Controls)");

        if (resources.Length > 0)
            touchPredicates.Add("(k.KeyKind = @ResourceKind AND k.KeyValue IN @Resources)");

        if (surfaces.Length > 0)
            touchPredicates.Add("(k.KeyKind = @SurfaceKind AND k.KeyValue IN @Surfaces)");

        string touchFilter = string.Join(" OR ", touchPredicates);

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        string sql = $"""
            SELECT DISTINCT b.RiskExceptionId, b.FindingId, b.ControlId, b.ResourceId, b.SurfaceTokensJson,
                            b.ExpiresAtUtc, b.PolicyRevision
            FROM dbo.RiskExceptionConditionalRevalidationBindings b
            INNER JOIN dbo.RiskExceptionConditionalRevalidationKeys k
              ON b.TenantId = k.TenantId AND b.WorkspaceId = k.WorkspaceId AND b.ProjectId = k.ProjectId
             AND b.RiskExceptionId = k.RiskExceptionId
            WHERE b.TenantId = @TenantId AND b.WorkspaceId = @WorkspaceId AND b.ProjectId = @ProjectId
              AND ({touchFilter})
            ORDER BY b.RiskExceptionId;
            """;

        IEnumerable<BindingRow> rows = await connection.QueryAsync<BindingRow>(
            sql,
            new
            {
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                FindingKind = (byte)ConditionalRiskAcceptanceRevalidationKeyKind.Finding,
                ControlKind = (byte)ConditionalRiskAcceptanceRevalidationKeyKind.Control,
                ResourceKind = (byte)ConditionalRiskAcceptanceRevalidationKeyKind.Resource,
                SurfaceKind = (byte)ConditionalRiskAcceptanceRevalidationKeyKind.Surface,
                Findings = findings,
                Controls = controls,
                Resources = resources,
                Surfaces = surfaces,
            });

        List<ConditionalRiskAcceptanceRevalidationBindingRow> bindings = new();

        foreach (BindingRow row in rows)
        {
            string[] surfaceTokens = JsonSerializer.Deserialize<string[]>(row.SurfaceTokensJson, JsonOptions) ?? [];

            bindings.Add(new ConditionalRiskAcceptanceRevalidationBindingRow(
                row.RiskExceptionId,
                row.FindingId,
                row.ControlId,
                row.ResourceId,
                surfaceTokens,
                row.ExpiresAtUtc,
                row.PolicyRevision));
        }

        return bindings;
    }

    private static string[] NormalizeKeys(IReadOnlyList<string> values) =>
        values
            .Where(static value => !string.IsNullOrWhiteSpace(value))
            .Select(static value => value.Trim())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static value => value, StringComparer.Ordinal)
            .ToArray();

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