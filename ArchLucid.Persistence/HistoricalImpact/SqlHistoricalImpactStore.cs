using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Persistence.HistoricalImpact;

/// <summary>Append-only retained lineage and scoped reverse candidate lookup in the active tenant catalog.</summary>
public sealed class SqlHistoricalImpactStore(ISqlConnectionFactory connections, IScopeContextProvider scopeProvider)
    : IHistoricalImpactStore
{
    private const string AuthorityInventory = """
        SELECT RunId AS SourceId FROM dbo.Runs
        WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ScopeProjectId = @ProjectId
          AND LegacyRunStatus = N'Committed' AND CompletedUtc IS NOT NULL AND GoldenManifestId IS NOT NULL
        """;

    private const string SecureNowInventory = """
        SELECT SnapshotId AS SourceId FROM dbo.AzureInventorySnapshots
        WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId AND CapturedUtc IS NOT NULL
        """;

    public async Task<WriteResult> AppendAsync(ProjectScopeKey scope, Source source, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        VerifyScope(scope, source.Product);

        if (source.SourceId == Guid.Empty || !IsDigest(source.WitnessSha256) || source.Records.Count is < 1 or > MaxRecords)
            throw new ArgumentException("A bounded historical projection with a valid source witness is required.", nameof(source));

        string json = JsonSerializer.Serialize(source);

        if (Encoding.Unicode.GetByteCount(json) > MaxPayloadBytes)
            return WriteResult.SourceUnavailable;

        // Use the exact payload being hashed for candidate keys as well, not mutable caller-owned collections.
        Source frozen = JsonSerializer.Deserialize<Source>(json)!;
        var index = new HistoricalReverseDependencyIndex(scope, frozen.Records.Select(record => record.Bind(scope)));
        byte[] payloadHash = SqlTextHash(json);
        var keys = frozen.Records.SelectMany(record => record.Components)
            .Where(pin => IsIdentity(pin.ComponentId) && Enum.IsDefined(pin.Kind))
            .Select(pin => ((byte)pin.Kind, pin.ComponentId)).Distinct()
            .Select(key => new { Kind = key.Item1, Id = Convert.ToHexString(IdentityHash(key.ComponentId)) });

        var parameters = new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, Product = (byte)frozen.Product, frozen.SourceId,
            Hash = payloadHash, Json = json, Incomplete = index.HasIncompleteLineage, Keys = JsonSerializer.Serialize(keys)
        };
        string inventory = Inventory(frozen.Product);
        string sql = $"""
            IF NOT EXISTS (SELECT 1 FROM ({inventory}) AS retained WHERE retained.SourceId = @SourceId)
                SELECT 3;
            ELSE
            BEGIN
                DECLARE @Existing BINARY(32);
                SELECT @Existing = ProjectionSha256 FROM dbo.HistoricalImpactSources WITH (UPDLOCK, HOLDLOCK)
                WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
                  AND Product = @Product AND SourceId = @SourceId;

                IF @Existing IS NOT NULL
                    SELECT CASE WHEN @Existing = @Hash THEN 1 ELSE 2 END;
                ELSE
                BEGIN
                    INSERT dbo.HistoricalImpactSources
                        (TenantId, WorkspaceId, ProjectId, Product, SourceId, RunId, SnapshotId,
                         ProjectionSha256, ProjectionJson, HasIncompleteLineage)
                    VALUES (@TenantId, @WorkspaceId, @ProjectId, @Product, @SourceId,
                        CASE WHEN @Product = 1 THEN @SourceId END, CASE WHEN @Product = 2 THEN @SourceId END,
                        @Hash, @Json, @Incomplete);

                    INSERT dbo.HistoricalImpactComponents
                        (TenantId, WorkspaceId, ProjectId, Product, ComponentKind, ComponentIdSha256, SourceId)
                    SELECT @TenantId, @WorkspaceId, @ProjectId, @Product, ComponentKind,
                        CONVERT(BINARY(32), ComponentId, 2), @SourceId
                    FROM OPENJSON(@Keys) WITH (ComponentKind TINYINT '$.Kind', ComponentId VARCHAR(64) '$.Id');

                    SELECT 0;
                END
            END;
            """;
        await using SqlConnection db = await connections.CreateOpenConnectionAsync(cancellationToken);
        await using SqlTransaction tx = (SqlTransaction)await db.BeginTransactionAsync(cancellationToken);
        int result = await db.QuerySingleAsync<int>(new CommandDefinition(sql, parameters, tx, cancellationToken: cancellationToken));
        var outcome = result switch
        {
            0 => WriteResult.Created,
            1 => WriteResult.AlreadyCurrent,
            2 => WriteResult.Conflict,
            3 => WriteResult.SourceUnavailable,
            _ => throw new InvalidOperationException("Unexpected historical impact write outcome."),
        };
        await tx.CommitAsync(cancellationToken);

        return outcome;
    }

    public async Task<Page> ReadAsync(ProjectScopeKey scope, Product product, Defect? candidate,
        Guid? afterSourceId, int take, CancellationToken cancellationToken)
    {
        VerifyScope(scope, product);

        if (take is < 1 or > MaxPageSize || afterSourceId == Guid.Empty)
            throw new ArgumentOutOfRangeException(nameof(take), "Invalid historical impact page size or cursor.");

        var parameters = new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, Product = (byte)product, Take = take + 1,
            After = afterSourceId, IncludeAll = candidate is null, Kind = (byte)(candidate?.Kind ?? default),
            Component = candidate is null ? null : IdentityHash(candidate.ComponentId)
        };
        string sql = $"""
            SELECT TOP (@Take) retained.SourceId, source.ProjectionSha256, source.ProjectionJson
            FROM ({Inventory(product)}) AS retained
            LEFT JOIN dbo.HistoricalImpactSources AS source
              ON source.SourceId = retained.SourceId AND source.Product = @Product
             AND source.TenantId = @TenantId AND source.WorkspaceId = @WorkspaceId AND source.ProjectId = @ProjectId
            WHERE (@After IS NULL OR retained.SourceId > @After)
              AND (@IncludeAll = 1 OR source.SourceId IS NULL OR source.HasIncompleteLineage = 1 OR EXISTS
                  (SELECT 1 FROM dbo.HistoricalImpactComponents AS component
                   WHERE component.TenantId = @TenantId AND component.WorkspaceId = @WorkspaceId
                     AND component.ProjectId = @ProjectId AND component.Product = @Product
                     AND component.ComponentKind = @Kind AND component.ComponentIdSha256 = @Component
                     AND component.SourceId = retained.SourceId))
            ORDER BY retained.SourceId;
            """;
        await using SqlConnection db = await connections.CreateOpenConnectionAsync(cancellationToken);
        var rows = (await db.QueryAsync<(Guid Id, byte[]? Hash, string? Json)>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).AsList();

        return new(rows.Take(take).Select(row => new RetainedSource(row.Id, ReadProjection(row.Hash, row.Json))).ToArray(),
            rows.Count > take ? rows[take - 1].Id : null);
    }

    private void VerifyScope(ProjectScopeKey scope, Product product)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (scope != ProjectScopeKey.From(scopeProvider.GetCurrentScope()))
            throw new InvalidOperationException("Historical impact storage requires the active project scope.");

        if (!Enum.IsDefined(product))
            throw new ArgumentOutOfRangeException(nameof(product));
    }

    private static string Inventory(Product product) => product == Product.Authority ? AuthorityInventory : SecureNowInventory;

    private static byte[] IdentityHash(string id) => SHA256.HashData(Encoding.UTF8.GetBytes(id));

    private static byte[] SqlTextHash(string json) => SHA256.HashData(Encoding.Unicode.GetBytes(json));

    private static Source? ReadProjection(byte[]? hash, string? json)
    {
        if (hash is null || json is null || Encoding.Unicode.GetByteCount(json) > MaxPayloadBytes ||
            !CryptographicOperations.FixedTimeEquals(SqlTextHash(json), hash))
            return null;

        try
        {
            Source? source = JsonSerializer.Deserialize<Source>(json);

            return source is { Records.Count: >= 1 and <= MaxRecords } && IsDigest(source.WitnessSha256) ? source : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
