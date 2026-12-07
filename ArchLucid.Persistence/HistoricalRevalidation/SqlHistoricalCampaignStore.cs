using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Connections;

using Dapper;

using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Persistence.HistoricalRevalidation;

/// <summary>Scope-routed campaign plans and separate append-only results. No historical artifact payloads are stored here.</summary>
public sealed class SqlHistoricalCampaignStore(ISqlConnectionFactory connections, IScopeContextProvider scopes) : IHistoricalCampaignStore
{
    private const string Key = "TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId AND CampaignId = @CampaignId";

    public async Task<Plan?> ReadAsync(ProjectScopeKey scope, Guid campaignId, CancellationToken cancellationToken)
    {
        var parameters = Bind(scope, campaignId);
        const string sql = $"SELECT PlanJson FROM dbo.HistoricalRevalidationCampaigns WHERE {Key};";
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        var json = await db.QuerySingleOrDefaultAsync<string>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return json is null ? null : JsonSerializer.Deserialize<Plan>(json);
    }

    public async Task<Admission> AdmitAsync(ProjectScopeKey scope, Plan plan, IArchLucidUnitOfWork transaction,
        CancellationToken cancellationToken)
    {
        var parameters = Bind(scope, plan.Request.Id);
        RequireTransaction(transaction);
        if (plan.Items.Count > MaxItems || plan.Items.Select(item => item.Id).Distinct().Count() != plan.Items.Count)
            throw new ArgumentException("Invalid historical campaign plan.", nameof(plan));

        parameters.Add("Plan", Encode(plan, MaxPlanBytes));
        parameters.Add("RequestHash", SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { plan.Request, plan.Defect, plan.ActorId })));
        const string sql = $"""
            DECLARE @Prior BINARY(32);
            SELECT @Prior = RequestHash FROM dbo.HistoricalRevalidationCampaigns WITH (UPDLOCK, HOLDLOCK) WHERE {Key};
            IF @Prior IS NOT NULL
                SELECT CASE WHEN @Prior = @RequestHash THEN 1 ELSE 2 END;
            ELSE
            BEGIN
                INSERT dbo.HistoricalRevalidationCampaigns
                    (TenantId, WorkspaceId, ProjectId, CampaignId, RequestHash, PlanJson)
                VALUES (@TenantId, @WorkspaceId, @ProjectId, @CampaignId, @RequestHash, @Plan);
                SELECT 0;
            END;
            """;
        int result = await transaction.Connection.QuerySingleAsync<int>(
            new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
        return result switch
        {
            0 => Admission.Created,
            1 => Admission.Existing,
            2 => Admission.Conflict,
            _ => throw new InvalidOperationException("Unexpected historical campaign admission outcome."),
        };
    }

    public async Task<IReadOnlyList<Result>> ReadResultsAsync(ProjectScopeKey scope, Guid campaignId, CancellationToken cancellationToken)
    {
        var parameters = Bind(scope, campaignId);
        const string sql = $"SELECT ResultJson FROM dbo.HistoricalRevalidationResults WHERE {Key} ORDER BY ItemId;";
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        var items = await db.QueryAsync<string>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return items.Select(item => JsonSerializer.Deserialize<Result>(item)
            ?? throw new InvalidDataException("Historical campaign result is invalid.")).ToArray();
    }

    public async Task<bool> AppendAsync(ProjectScopeKey scope, Guid campaignId, Result result,
        IArchLucidUnitOfWork transaction, CancellationToken cancellationToken)
    {
        var parameters = Bind(scope, campaignId);
        RequireTransaction(transaction);
        parameters.Add("ItemId", result.ItemId);
        parameters.Add("Outcome", Encode(result, MaxResultBytes));
        const string sql = $"""
            IF NOT EXISTS
            (
                SELECT 1 FROM dbo.HistoricalRevalidationCampaigns
                WHERE {Key} AND EXISTS
                    (SELECT 1 FROM OPENJSON(PlanJson, '$.Items') WITH (Id UNIQUEIDENTIFIER '$.Id') AS items WHERE Id = @ItemId)
            )
                SELECT 0;
            ELSE IF EXISTS
                (SELECT 1 FROM dbo.HistoricalRevalidationResults WITH (UPDLOCK, HOLDLOCK) WHERE {Key} AND ItemId = @ItemId)
                SELECT 0;
            ELSE
            BEGIN
                INSERT dbo.HistoricalRevalidationResults (TenantId, WorkspaceId, ProjectId, CampaignId, ItemId, ResultJson)
                VALUES (@TenantId, @WorkspaceId, @ProjectId, @CampaignId, @ItemId, @Outcome);
                SELECT 1;
            END;
            """;
        return await transaction.Connection.QuerySingleAsync<int>(
            new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken)) == 1;
    }

    private DynamicParameters Bind(ProjectScopeKey scope, Guid id)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (scope != ProjectScopeKey.From(scopes.GetCurrentScope()))
            throw new UnauthorizedAccessException("Historical campaign storage requires the active project.");
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        return new DynamicParameters(new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, CampaignId = id });
    }

    private static void RequireTransaction(IArchLucidUnitOfWork transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        if (!transaction.SupportsExternalTransaction || transaction.Connection is null || transaction.Transaction is null)
            throw new InvalidOperationException("Historical campaign writes require the audit and checkpoint transaction.");
    }

    private static string Encode<T>(T value, int limit)
    {
        string json = JsonSerializer.Serialize(value);
        if (Encoding.Unicode.GetByteCount(json) > limit)
            throw new ArgumentException("Historical campaign payload exceeds its size budget.", nameof(value));
        return json;
    }
}
