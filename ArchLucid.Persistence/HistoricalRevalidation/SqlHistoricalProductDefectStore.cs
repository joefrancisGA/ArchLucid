using System.Text.Json;

using ArchLucid.Contracts.Serialization;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Persistence.Connections;

using Dapper;

namespace ArchLucid.Persistence.HistoricalRevalidation;

/// <summary>System-catalog persistence for global product defects. Confirmed rows are not updated.</summary>
public sealed class SqlHistoricalProductDefectStore(ISystemSqlConnectionFactory connections) : IHistoricalProductDefectStore
{
    public async Task<HistoricalProductDefectRecord?> ReadAsync(Guid defectId, CancellationToken cancellationToken)
    {
        const string defectSql = """
            SELECT DefectId, Status, ComponentKind, ComponentId, AffectedVersionsJson, AffectedSha256Json,
                   Severity, CorrectedVersion, CorrectedSha256, CreatedBy, CreatedUtc, ConfirmedBy, ConfirmedUtc
            FROM dbo.HistoricalProductDefects WHERE DefectId = @DefectId;
            """;
        const string imageSql = """
            SELECT Product, Mode, ImageId, EngineBuild, RuntimeVersion, DependencyVersion,
                   ConfigurationVersion, OutputSchema, CanonicalizationVersion
            FROM dbo.HistoricalProductDefectImages WHERE DefectId = @DefectId ORDER BY Product;
            """;
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        DefectRow? row = await db.QuerySingleOrDefaultAsync<DefectRow>(
            new CommandDefinition(defectSql, new { DefectId = defectId }, cancellationToken: cancellationToken));

        if (row is null)
            return null;

        IEnumerable<HistoricalProductDefectImageBinding> images = await db.QueryAsync<HistoricalProductDefectImageBinding>(
            new CommandDefinition(imageSql, new { DefectId = defectId }, cancellationToken: cancellationToken));
        return Map(row, images.ToArray());
    }

    public async Task<HistoricalProductDefectWriteOutcome> CreateDraftAsync(
        HistoricalProductDefectRecord draft,
        CancellationToken cancellationToken)
    {
        const string sql = """
            IF EXISTS (
                SELECT 1 FROM dbo.HistoricalProductDefects WITH (UPDLOCK, HOLDLOCK) WHERE DefectId = @DefectId)
                SELECT 2;
            ELSE
            BEGIN
                INSERT dbo.HistoricalProductDefects
                    (DefectId, Status, ComponentKind, ComponentId, AffectedVersionsJson, AffectedSha256Json,
                     Severity, CorrectedVersion, CorrectedSha256, CreatedBy, CreatedUtc, ConfirmedBy, ConfirmedUtc)
                VALUES
                    (@DefectId, N'Draft', @ComponentKind, @ComponentId, @AffectedVersionsJson, @AffectedSha256Json,
                     @Severity, @CorrectedVersion, @CorrectedSha256, @CreatedBy, @CreatedUtc, NULL, NULL);
                SELECT 0;
            END;
            """;
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        // Keep the key-range lock until the insert commits, even when the draft key is absent.
        await using var tx = await db.BeginTransactionAsync(cancellationToken);
        int result = await db.QuerySingleAsync<int>(new CommandDefinition(sql, new
        {
            draft.DefectId,
            ComponentKind = draft.ComponentKind.ToString(),
            draft.ComponentId,
            AffectedVersionsJson = JsonSerializer.Serialize(draft.AffectedVersions),
            AffectedSha256Json = JsonSerializer.Serialize(draft.AffectedSha256Digests),
            Severity = draft.Severity.ToString(),
            draft.CorrectedVersion,
            draft.CorrectedSha256,
            draft.CreatedBy,
            draft.CreatedUtc,
        }, tx, cancellationToken: cancellationToken));
        await tx.CommitAsync(cancellationToken);
        return result == 0 ? HistoricalProductDefectWriteOutcome.Created : HistoricalProductDefectWriteOutcome.Conflict;
    }

    public async Task<HistoricalProductDefectWriteOutcome> AddImageAsync(
        Guid defectId,
        HistoricalProductDefectImageBinding image,
        CancellationToken cancellationToken)
    {
        const string sql = """
            DECLARE @Status NVARCHAR(32);
            SELECT @Status = Status FROM dbo.HistoricalProductDefects WITH (UPDLOCK, HOLDLOCK) WHERE DefectId = @DefectId;
            IF @Status IS NULL
                SELECT 3;
            ELSE IF @Status <> N'Draft'
                SELECT 4;
            ELSE IF EXISTS (
                SELECT 1 FROM dbo.HistoricalProductDefectImages WHERE DefectId = @DefectId AND Product = @Product)
                SELECT 2;
            ELSE
            BEGIN
                INSERT dbo.HistoricalProductDefectImages
                    (DefectId, Product, Mode, ImageId, EngineBuild, RuntimeVersion, DependencyVersion,
                     ConfigurationVersion, OutputSchema, CanonicalizationVersion)
                VALUES
                    (@DefectId, @Product, @Mode, @ImageId, @EngineBuild, @RuntimeVersion, @DependencyVersion,
                     @ConfigurationVersion, @OutputSchema, @CanonicalizationVersion);
                SELECT 1;
            END;
            """;
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        await using var tx = await db.BeginTransactionAsync(cancellationToken);
        int result = await db.QuerySingleAsync<int>(new CommandDefinition(sql, new
        {
            DefectId = defectId,
            image.Product,
            image.Mode,
            image.ImageId,
            image.EngineBuild,
            image.RuntimeVersion,
            image.DependencyVersion,
            image.ConfigurationVersion,
            image.OutputSchema,
            image.CanonicalizationVersion,
        }, tx, cancellationToken: cancellationToken));
        await tx.CommitAsync(cancellationToken);
        return MapWrite(result);
    }

    public async Task<HistoricalProductDefectWriteOutcome> ConfirmAsync(
        Guid defectId,
        string confirmedBy,
        DateTimeOffset confirmedUtc,
        CancellationToken cancellationToken)
    {
        const string sql = """
            DECLARE @Status NVARCHAR(32);
            SELECT @Status = Status FROM dbo.HistoricalProductDefects WITH (UPDLOCK, HOLDLOCK) WHERE DefectId = @DefectId;
            IF @Status IS NULL
                SELECT 3;
            ELSE IF @Status <> N'Draft'
                SELECT 4;
            ELSE IF NOT EXISTS (SELECT 1 FROM dbo.HistoricalProductDefectImages WHERE DefectId = @DefectId)
                SELECT 5;
            ELSE
            BEGIN
                UPDATE dbo.HistoricalProductDefects
                SET Status = N'Confirmed', ConfirmedBy = @ConfirmedBy, ConfirmedUtc = @ConfirmedUtc
                WHERE DefectId = @DefectId AND Status = N'Draft';
                SELECT 6;
            END;
            """;
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        await using var tx = await db.BeginTransactionAsync(cancellationToken);
        int result = await db.QuerySingleAsync<int>(new CommandDefinition(sql, new
        {
            DefectId = defectId,
            ConfirmedBy = confirmedBy,
            ConfirmedUtc = confirmedUtc,
        }, tx, cancellationToken: cancellationToken));
        await tx.CommitAsync(cancellationToken);
        return MapWrite(result);
    }

    public async Task<IReadOnlyList<HistoricalProductDefectImageBinding>> ReadConfirmedImageBindingsAsync(
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT i.Product, i.Mode, i.ImageId, i.EngineBuild, i.RuntimeVersion, i.DependencyVersion,
                   i.ConfigurationVersion, i.OutputSchema, i.CanonicalizationVersion
            FROM dbo.HistoricalProductDefectImages i
            INNER JOIN dbo.HistoricalProductDefects d ON d.DefectId = i.DefectId
            WHERE d.Status = N'Confirmed'
            ORDER BY i.DefectId, i.Product;
            """;
        await using var db = await connections.CreateOpenConnectionAsync(cancellationToken);
        IEnumerable<HistoricalProductDefectImageBinding> rows = await db.QueryAsync<HistoricalProductDefectImageBinding>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));

        return rows.ToArray();
    }

    private static HistoricalProductDefectWriteOutcome MapWrite(int result) => result switch
    {
        0 => HistoricalProductDefectWriteOutcome.Created,
        1 => HistoricalProductDefectWriteOutcome.Updated,
        2 => HistoricalProductDefectWriteOutcome.Conflict,
        3 => HistoricalProductDefectWriteOutcome.NotFound,
        4 => HistoricalProductDefectWriteOutcome.AlreadyConfirmed,
        5 => HistoricalProductDefectWriteOutcome.ImageRequired,
        6 => HistoricalProductDefectWriteOutcome.Confirmed,
        _ => throw new InvalidOperationException("Unexpected product-defect write outcome."),
    };

    private static HistoricalProductDefectRecord Map(DefectRow row, IReadOnlyList<HistoricalProductDefectImageBinding> images) =>
        new(
            row.DefectId,
            ParseStatus(row.Status),
            ParseKind(row.ComponentKind),
            row.ComponentId,
            JsonSerializer.Deserialize<string[]>(row.AffectedVersionsJson) ?? [],
            JsonSerializer.Deserialize<string[]>(row.AffectedSha256Json) ?? [],
            ParseSeverity(row.Severity),
            row.CorrectedVersion,
            row.CorrectedSha256.Trim(),
            row.CreatedBy,
            row.CreatedUtc,
            row.ConfirmedBy,
            row.ConfirmedUtc,
            images);

    private static HistoricalProductDefectStatus ParseStatus(string value)
    {
        if (DefinedEnum.TryParse(value, ignoreCase: false, out HistoricalProductDefectStatus status))
            return status;

        throw new InvalidDataException("Product defect status is invalid.");
    }

    private static HistoricalLineage.ComponentKind ParseKind(string value)
    {
        if (DefinedEnum.TryParse(value, ignoreCase: false, out HistoricalLineage.ComponentKind kind))
            return kind;

        throw new InvalidDataException("Product defect component kind is invalid.");
    }

    private static HistoricalCampaign.Severity ParseSeverity(string value)
    {
        if (DefinedEnum.TryParse(value, ignoreCase: false, out HistoricalCampaign.Severity severity))
            return severity;

        throw new InvalidDataException("Product defect severity is invalid.");
    }

    private sealed class DefectRow
    {
        public Guid DefectId { get; init; }
        public string Status { get; init; } = "";
        public string ComponentKind { get; init; } = "";
        public string ComponentId { get; init; } = "";
        public string AffectedVersionsJson { get; init; } = "[]";
        public string AffectedSha256Json { get; init; } = "[]";
        public string Severity { get; init; } = "";
        public string CorrectedVersion { get; init; } = "";
        public string CorrectedSha256 { get; init; } = "";
        public string CreatedBy { get; init; } = "";
        public DateTimeOffset CreatedUtc { get; init; }
        public string? ConfirmedBy { get; init; }
        public DateTimeOffset? ConfirmedUtc { get; init; }
    }
}
