using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Connections;

using Dapper;

namespace ArchLucid.Persistence.HistoricalRevalidation;

/// <summary>Scope-routed append-only assessment supersession rows. No assessment payloads are stored here.</summary>
public sealed class SqlAssessmentCorrectionSupersessionStore(ISqlConnectionFactory connections, IScopeContextProvider scopes)
    : IAssessmentCorrectionSupersessionStore
{
    private const string ScopeKey =
        "TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId AND SupersessionId = @SupersessionId";

    private const int MaxRowBytes = 65_536;

    public async Task<IReadOnlyList<AssessmentCorrectionSupersession>> ReadForOriginalAssessmentAsync(
        ProjectScopeKey scope,
        Guid originalAssessmentId,
        CancellationToken cancellationToken)
    {
        DemandScope(scope);
        const string sql = """
            SELECT RowJson FROM dbo.AssessmentCorrectionSupersessions
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
              AND OriginalAssessmentId = @OriginalAssessmentId
            ORDER BY RecordedAtUtc, SupersessionId;
            """;
        var parameters = new
        {
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            OriginalAssessmentId = originalAssessmentId,
        };
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        var rows = await db.QueryAsync<string>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.Select(Deserialize).ToArray();
    }

    public async Task<AssessmentCorrectionSupersessionAppendOutcome> AppendAsync(
        ProjectScopeKey scope,
        AssessmentCorrectionSupersession row,
        IArchLucidUnitOfWork transaction,
        CancellationToken cancellationToken)
    {
        DemandScope(scope);
        ArgumentNullException.ThrowIfNull(row);
        RequireTransaction(transaction);
        ValidateRow(row);
        string json = JsonSerializer.Serialize(row);
        if (Encoding.Unicode.GetByteCount(json) > MaxRowBytes)
            throw new ArgumentException("Assessment supersession row exceeds storage limit.", nameof(row));

        byte[] fingerprint = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        var parameters = new DynamicParameters(new
        {
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            row.SupersessionId,
            row.OriginalAssessmentId,
            row.RecordedAtUtc,
            Row = json,
            Fingerprint = fingerprint,
        });

        const string sql = $"""
            DECLARE @Prior BINARY(32);
            SELECT @Prior = RowFingerprint FROM dbo.AssessmentCorrectionSupersessions WITH (UPDLOCK, HOLDLOCK) WHERE {ScopeKey};
            IF @Prior IS NOT NULL
                SELECT CASE WHEN @Prior = @Fingerprint THEN 1 ELSE 2 END;
            ELSE
            BEGIN
                INSERT dbo.AssessmentCorrectionSupersessions
                    (TenantId, WorkspaceId, ProjectId, SupersessionId, OriginalAssessmentId, RecordedAtUtc,
                     RowFingerprint, RowJson)
                VALUES (@TenantId, @WorkspaceId, @ProjectId, @SupersessionId, @OriginalAssessmentId, @RecordedAtUtc,
                        @Fingerprint, @Row);
                SELECT 0;
            END;
            """;

        int result = await transaction.Connection.QuerySingleAsync<int>(
            new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));

        return result switch
        {
            0 => AssessmentCorrectionSupersessionAppendOutcome.Created,
            1 => AssessmentCorrectionSupersessionAppendOutcome.Existing,
            2 => AssessmentCorrectionSupersessionAppendOutcome.Conflict,
            _ => throw new InvalidOperationException("Unexpected assessment supersession append outcome."),
        };
    }

    private static AssessmentCorrectionSupersession Deserialize(string json) =>
        JsonSerializer.Deserialize<AssessmentCorrectionSupersession>(json)
        ?? throw new InvalidDataException("Assessment supersession row is invalid.");

    private static void ValidateRow(AssessmentCorrectionSupersession row)
    {
        if (row.SupersessionId == Guid.Empty || row.OriginalAssessmentId == Guid.Empty || row.CorrectedAssessmentId == Guid.Empty)
            throw new ArgumentException("Assessment supersession identifiers are required.", nameof(row));

        if (string.IsNullOrWhiteSpace(row.OriginalDescriptorSha256) || string.IsNullOrWhiteSpace(row.CorrectedOutputSha256))
            throw new ArgumentException("Assessment supersession digests are required.", nameof(row));

        if (string.IsNullOrWhiteSpace(row.ActorPrincipalId))
            throw new ArgumentException("Assessment supersession actor is required.", nameof(row));
    }

    private void DemandScope(ProjectScopeKey scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ScopeContext current = scopes.GetCurrentScope();

        if (current.TenantId != scope.TenantId || current.WorkspaceId != scope.WorkspaceId || current.ProjectId != scope.ProjectId)
            throw new UnauthorizedAccessException("Assessment supersession access is limited to the active project scope.");
    }

    private static void RequireTransaction(IArchLucidUnitOfWork transaction)
    {
        if (transaction.Connection is null || transaction.Transaction is null)
            throw new InvalidOperationException("Assessment supersession writes require an active SQL transaction.");
    }
}