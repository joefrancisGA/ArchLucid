using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Persistence.InfraEvidence;

/// <summary>Append-only historical observations and exact observation bindings to existing designations.</summary>
public sealed class SqlPostureObservationLedger(ISqlConnectionFactory connections, IScopeContextProvider scopes)
    : IPostureObservationLedger, IPostureBaselineAdoption, IPostureBaselineHistory
{
    private const string Scope = "TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId";
    private const string ObservationKey = Scope + """

        AND SubscriptionId = @SubscriptionId AND SnapshotId = @CaptureId AND ProjectionSha256 = @Projection
        """;
    private const int MaxPayloadBytes = 1_500_000;

    public async Task<WriteResult> AppendAsync(ProjectScopeKey scope, Observation observation, CancellationToken ct)
    {
        DemandScope(scope);
        observation = Freeze(observation);
        string json = JsonSerializer.Serialize(observation);
        if (Encoding.Unicode.GetByteCount(json) > MaxPayloadBytes)
            return WriteResult.SourceUnavailable;

        const string sql = $"""
            IF NOT EXISTS (
                SELECT 1 FROM dbo.AzureInventorySnapshots WITH (HOLDLOCK)
                WHERE {Scope} AND SnapshotId = @CaptureId AND CapturedUtc = @EffectiveUtc
                  AND SubscriptionId = CONVERT(NVARCHAR(36), @SubscriptionId))
                SELECT 3;
            ELSE
            BEGIN
                DECLARE @Existing BINARY(32);
                SELECT @Existing = PayloadSha256 FROM dbo.PostureObservations WITH (UPDLOCK, HOLDLOCK)
                WHERE {ObservationKey};
                IF @Existing IS NOT NULL
                    SELECT CASE WHEN @Existing = @Hash THEN 1 ELSE 2 END;
                ELSE
                BEGIN
                    INSERT dbo.PostureObservations
                        (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256,
                         EffectiveUtc, PayloadSha256, ObservationJson)
                    VALUES (@TenantId, @WorkspaceId, @ProjectId, @SubscriptionId, @CaptureId, @Projection,
                            @EffectiveUtc, @Hash, @Json);
                    SELECT 0;
                END
            END;
            """;
        var parameters = new DynamicParameters(new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, observation.SubscriptionId,
            observation.CaptureId, Projection = Convert.FromHexString(observation.ProjectionSha256),
            Hash = Hash(json), Json = json,
        });
        parameters.Add("EffectiveUtc", observation.EffectiveUtc, DbType.DateTime2);
        return await WriteAsync(sql, parameters, ct);
    }

    public Task<WriteResult> AcceptAsync(ProjectScopeKey scope, Guid designationId, Guid captureId,
        Guid subscriptionId, string projectionSha256, CancellationToken ct)
    {
        DemandScope(scope);
        if (designationId == Guid.Empty || captureId == Guid.Empty || subscriptionId == Guid.Empty ||
            !IsSha256(projectionSha256))
            throw new ArgumentException("A designation and its exact scoped observation projection are required.");

        const string sql = $"""
            DECLARE @ExistingSnapshot UNIQUEIDENTIFIER, @ExistingSubscription UNIQUEIDENTIFIER,
                    @ExistingProjection BINARY(32), @DesignatedUtc DATETIME2(7);
            SELECT @ExistingSnapshot = SnapshotId, @ExistingSubscription = SubscriptionId,
                   @ExistingProjection = ProjectionSha256
            FROM dbo.PostureBaselineBindings WITH (UPDLOCK, HOLDLOCK)
            WHERE {Scope} AND DesignationId = @DesignationId;
            IF @ExistingSnapshot IS NOT NULL
                SELECT CASE WHEN @ExistingSnapshot = @CaptureId AND @ExistingSubscription = @SubscriptionId
                    AND @ExistingProjection = @Projection THEN 1 ELSE 2 END;
            ELSE
            BEGIN
                SELECT @DesignatedUtc = DesignatedUtc FROM dbo.AzureInventoryBaselines WITH (HOLDLOCK)
                WHERE {Scope} AND BaselineId = @DesignationId AND SnapshotId = @CaptureId AND BaselineKind = @Security
                  AND LOWER(SubscriptionId) = LOWER(CONVERT(NVARCHAR(36), @SubscriptionId));
                IF @DesignatedUtc IS NULL OR NOT EXISTS (
                    SELECT 1 FROM dbo.PostureObservations WITH (HOLDLOCK) WHERE {ObservationKey}
                        AND EffectiveUtc <= @DesignatedUtc AND JSON_VALUE(ObservationJson, '$.Complete') = N'true')
                    SELECT 3;
                ELSE
                BEGIN
                    INSERT dbo.PostureBaselineBindings
                        (TenantId, WorkspaceId, ProjectId, DesignationId, SubscriptionId, SnapshotId,
                         ProjectionSha256, AcceptedUtc)
                    VALUES (@TenantId, @WorkspaceId, @ProjectId, @DesignationId, @SubscriptionId, @CaptureId,
                            @Projection, SYSUTCDATETIME());
                    SELECT 0;
                END
            END;
            """;
        return WriteAsync(sql, new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, DesignationId = designationId, CaptureId = captureId,
            SubscriptionId = subscriptionId, Projection = Convert.FromHexString(projectionSha256),
            Security = (int)AzureInventoryBaselineKind.Security,
        }, ct);
    }

    public async Task<Guid?> AdoptAsync(ProjectScopeKey scope, Guid captureId, string projectionSha256,
        string actor, string? notes, CancellationToken ct)
    {
        DemandScope(scope);
        if (captureId == Guid.Empty || !IsSha256(projectionSha256) || string.IsNullOrWhiteSpace(actor)
            || actor.Length > 256 || notes is { Length: > 2000 })
            throw new ArgumentException("An exact capture, projection and authenticated actor are required.");

        // Acquire the same snapshot-to-observation lock order as AppendAsync. The exact observation's
        // update lock serializes adoptions, even when there is not yet a binding for this projection.
        const string readSource = $"""
            DECLARE @SubscriptionId UNIQUEIDENTIFIER, @ObservedUtc DATETIME2(7);
            SELECT @SubscriptionId = TRY_CONVERT(UNIQUEIDENTIFIER, SubscriptionId), @ObservedUtc = CapturedUtc
            FROM dbo.AzureInventorySnapshots WITH (HOLDLOCK)
            WHERE {Scope} AND SnapshotId = @CaptureId AND LEN(SubscriptionId) = 36
                AND CaptureStatus = @Succeeded;

            SELECT SnapshotId, SubscriptionId, ProjectionSha256, EffectiveUtc, PayloadSha256, ObservationJson
            FROM dbo.PostureObservations WITH (UPDLOCK, HOLDLOCK)
            WHERE {ObservationKey} AND EffectiveUtc = @ObservedUtc AND EffectiveUtc <= SYSUTCDATETIME();
            """;
        await using SqlConnection db = await connections.CreateOpenConnectionAsync(ct);
        await using SqlTransaction tx = (SqlTransaction)await db.BeginTransactionAsync(ct);
        byte[] projection = Convert.FromHexString(projectionSha256);
        LedgerRow? source = await db.QuerySingleOrDefaultAsync<LedgerRow>(new CommandDefinition(readSource,
            new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, CaptureId = captureId, Projection = projection,
                Succeeded = (int)AzureInventoryCaptureStatus.Succeeded }, tx, cancellationToken: ct));
        if (source is null || !Read(source).Complete)
            return null;

        // The designation is the durable actor/time record. Commit it with its binding or not at all.
        // Replays never revise the first actor, acceptance time or notes, and never re-adopt prior state.
        const string adopt = $"""
            DECLARE @Prior UNIQUEIDENTIFIER, @ExistingCount INT, @Now DATETIME2(7) = SYSUTCDATETIME();
            SELECT @ExistingCount = COUNT(*)
            FROM (SELECT TOP (2) DesignationId FROM dbo.PostureBaselineBindings WITH (UPDLOCK, HOLDLOCK)
                WHERE {ObservationKey}) observedBindings;
            IF @ExistingCount > 1
                SELECT CAST(NULL AS UNIQUEIDENTIFIER);
            ELSE IF @ExistingCount = 1
            BEGIN
                SELECT @Prior = DesignationId FROM dbo.PostureBaselineBindings WHERE {ObservationKey};
                SELECT @Prior;
            END
            ELSE
            BEGIN
                INSERT dbo.AzureInventoryBaselines
                    (BaselineId, TenantId, WorkspaceId, ProjectId, SnapshotId, BaselineKind,
                     SubscriptionId, DesignatedBy, DesignatedUtc, Notes)
                VALUES (@DesignationId, @TenantId, @WorkspaceId, @ProjectId, @CaptureId, @Security,
                        CONVERT(NVARCHAR(36), @SubscriptionId), @Actor, @Now, @Notes);

                INSERT dbo.PostureBaselineBindings
                    (TenantId, WorkspaceId, ProjectId, DesignationId, SubscriptionId, SnapshotId, ProjectionSha256, AcceptedUtc)
                VALUES (@TenantId, @WorkspaceId, @ProjectId, @DesignationId, @SubscriptionId, @CaptureId, @Projection, @Now);
                SELECT @DesignationId;
            END;
            """;
        Guid? designation = await db.QuerySingleAsync<Guid?>(new CommandDefinition(adopt,
            new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, CaptureId = captureId, source.SubscriptionId,
                Projection = projection, DesignationId = Guid.NewGuid(), Security = (int)AzureInventoryBaselineKind.Security,
                Actor = actor, Notes = notes }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return designation;
    }

    public async Task<Accepted?> ReadAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId,
        Guid designationId, CancellationToken ct)
    {
        DemandScope(scope);
        if (subscriptionId == Guid.Empty || designationId == Guid.Empty)
            throw new ArgumentException("Subscription and designation are required.");

        const string sql = """
            SELECT b.AcceptedUtc, o.SnapshotId, o.SubscriptionId, o.ProjectionSha256, o.EffectiveUtc,
                   o.PayloadSha256, o.ObservationJson
            FROM dbo.PostureBaselineBindings b JOIN dbo.PostureObservations o
              ON o.TenantId = b.TenantId AND o.WorkspaceId = b.WorkspaceId AND o.ProjectId = b.ProjectId
             AND o.SubscriptionId = b.SubscriptionId AND o.SnapshotId = b.SnapshotId
             AND o.ProjectionSha256 = b.ProjectionSha256
            WHERE b.TenantId = @TenantId AND b.WorkspaceId = @WorkspaceId AND b.ProjectId = @ProjectId
              AND b.SubscriptionId = @SubscriptionId AND b.DesignationId = @DesignationId;
            """;
        await using SqlConnection db = await connections.CreateOpenConnectionAsync(ct);
        LedgerRow? row = await db.QuerySingleOrDefaultAsync<LedgerRow>(new CommandDefinition(sql,
            new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, SubscriptionId = subscriptionId, DesignationId = designationId },
            cancellationToken: ct));
        return row?.AcceptedUtc is { } accepted ? new(designationId, Utc(accepted), Read(row)) : null;
    }

    public async Task<IReadOnlyList<Observation>> ListAsync(ProjectScopeKey scope, Guid subscriptionId,
        DateTime fromUtc, DateTime throughUtc, int limit, CancellationToken ct)
    {
        DemandScope(scope);
        if (subscriptionId == Guid.Empty || fromUtc.Kind != DateTimeKind.Utc ||
            throughUtc.Kind != DateTimeKind.Utc || fromUtc > throughUtc || limit is < 1 or > MaxObservations)
            throw new ArgumentException("A bounded, UTC observation window and subscription are required.");
        const string sql = $"""
            SELECT TOP (@Limit) SnapshotId, SubscriptionId, ProjectionSha256, EffectiveUtc, PayloadSha256, ObservationJson
            FROM dbo.PostureObservations
            WHERE {Scope} AND SubscriptionId = @SubscriptionId AND EffectiveUtc BETWEEN @FromUtc AND @ThroughUtc
            ORDER BY EffectiveUtc DESC, SnapshotId, ProjectionSha256;
            """;
        await using SqlConnection db = await connections.CreateOpenConnectionAsync(ct);
        var parameters = new DynamicParameters(new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, SubscriptionId = subscriptionId, Limit = limit,
        });
        parameters.Add("FromUtc", fromUtc, DbType.DateTime2);
        parameters.Add("ThroughUtc", throughUtc, DbType.DateTime2);
        var records = await db.QueryAsync<LedgerRow>(new CommandDefinition(sql, parameters, cancellationToken: ct));
        return records.Select(Read).ToArray();
    }

    public async Task<Accepted?> ReadLatestAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId, DateTime asOfUtc,
        CancellationToken ct)
    {
        DemandScope(scope);
        if (subscriptionId == Guid.Empty || asOfUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("An exact subscription and UTC time are required.");

        const string sql = """
            SELECT TOP (2) b.DesignationId, b.AcceptedUtc, o.SnapshotId, o.SubscriptionId, o.ProjectionSha256,
                   o.EffectiveUtc, o.PayloadSha256, o.ObservationJson
            FROM dbo.PostureBaselineBindings b JOIN dbo.PostureObservations o
              ON o.TenantId = b.TenantId AND o.WorkspaceId = b.WorkspaceId AND o.ProjectId = b.ProjectId
             AND o.SubscriptionId = b.SubscriptionId AND o.SnapshotId = b.SnapshotId
             AND o.ProjectionSha256 = b.ProjectionSha256
            WHERE b.TenantId = @TenantId AND b.WorkspaceId = @WorkspaceId AND b.ProjectId = @ProjectId
              AND b.SubscriptionId = @SubscriptionId AND b.AcceptedUtc <= @AsOfUtc
            ORDER BY b.AcceptedUtc DESC, b.DesignationId;
            """;
        await using SqlConnection db = await connections.CreateOpenConnectionAsync(ct);
        var parameters = new DynamicParameters(new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, SubscriptionId = subscriptionId });
        parameters.Add("AsOfUtc", asOfUtc, DbType.DateTime2);
        LedgerRow[] rows = (await db.QueryAsync<LedgerRow>(new CommandDefinition(sql, parameters, cancellationToken: ct))).ToArray();
        if (rows.Length == 0 || rows[0].AcceptedUtc is not { } accepted ||
            (rows.Length == 2 && rows[1].AcceptedUtc == accepted))
            return null;

        return new(rows[0].DesignationId, Utc(accepted), Read(rows[0]));
    }

    private async Task<WriteResult> WriteAsync(string sql, object parameters, CancellationToken ct)
    {
        await using SqlConnection db = await connections.CreateOpenConnectionAsync(ct);
        await using SqlTransaction tx = (SqlTransaction)await db.BeginTransactionAsync(ct);
        int result = await db.QuerySingleAsync<int>(new CommandDefinition(sql, parameters, tx, cancellationToken: ct));
        var outcome = result switch
        {
            0 => WriteResult.Recorded,
            1 => WriteResult.Duplicate,
            2 => WriteResult.Conflict,
            3 => WriteResult.SourceUnavailable,
            _ => throw new InvalidOperationException("Unexpected posture ledger write outcome."),
        };
        await tx.CommitAsync(ct);
        return outcome;
    }

    private void DemandScope(ProjectScopeKey scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ScopeContext active = scopes.GetCurrentScope();
        if (!scope.Matches(active.TenantId, active.WorkspaceId, active.ProjectId))
            throw new InvalidOperationException("The active project scope must match the posture ledger scope.");
    }

    private static Observation Read(LedgerRow row)
    {
        var observation = JsonSerializer.Deserialize<Observation>(row.ObservationJson);
        if (observation is null || observation.CaptureId != row.SnapshotId ||
            observation.SubscriptionId != row.SubscriptionId || observation.ProjectionSha256 != Convert.ToHexString(row.ProjectionSha256) ||
            observation.EffectiveUtc != Utc(row.EffectiveUtc) ||
            !CryptographicOperations.FixedTimeEquals(Hash(row.ObservationJson), row.PayloadSha256))
            throw new InvalidOperationException("The stored posture observation does not match its evidence binding.");
        return Freeze(observation);
    }

    private static DateTime Utc(DateTime date) => DateTime.SpecifyKind(date, DateTimeKind.Utc);
    private static byte[] Hash(string value) => SHA256.HashData(Encoding.Unicode.GetBytes(value));

    private sealed class LedgerRow
    {
        public Guid DesignationId { get; init; }
        public Guid SnapshotId { get; init; }
        public Guid SubscriptionId { get; init; }
        public DateTime EffectiveUtc { get; init; }
        public DateTime? AcceptedUtc { get; init; }
        public byte[] ProjectionSha256 { get; init; } = [];
        public byte[] PayloadSha256 { get; init; } = [];
        public string ObservationJson { get; init; } = "";
    }
}
