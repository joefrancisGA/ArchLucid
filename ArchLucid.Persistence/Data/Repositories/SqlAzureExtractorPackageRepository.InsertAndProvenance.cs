using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Configuration;
using ArchLucid.Persistence.Models;

using Dapper;

namespace ArchLucid.Persistence.Data.Repositories;

public sealed partial class SqlAzureExtractorPackageRepository
{
    public async Task InsertAsync(AzureExtractorPackageRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);

        const string sql = """
                           INSERT INTO dbo.AzureExtractorPackages
                           (
                               PackageId, TenantId, WorkspaceId, ProjectId, RunId, CreatedUtc,
                               SchemaVersion, ScriptVersion, CollectionTimestampUtc, SubscriptionId,
                               OriginalFileName, ManifestJson, PackageBytes
                           )
                           VALUES
                           (
                               @PackageId, @TenantId, @WorkspaceId, @ProjectId, @RunId, @CreatedUtc,
                               @SchemaVersion, @ScriptVersion, @CollectionTimestampUtc, @SubscriptionId,
                               @OriginalFileName, @ManifestJson, @PackageBytes
                           );
                           """;

        using System.Data.IDbConnection conn =
            await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await conn.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    record.PackageId,
                    record.TenantId,
                    record.WorkspaceId,
                    record.ProjectId,
                    record.RunId,
                    record.CreatedUtc,
                    record.SchemaVersion,
                    record.ScriptVersion,
                    record.CollectionTimestampUtc,
                    record.SubscriptionId,
                    record.OriginalFileName,
                    record.ManifestJson,
                    record.PackageBytes,
                },
                commandTimeout: DapperCommandTimeoutSeconds.Report,
                cancellationToken: cancellationToken));
    }

    public Task<AzureExtractorPackageProvenance?> TryGetLatestProvenanceByRunIdAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default) =>
        ReadProvenanceAsync(scope, runId, packageId: null, cancellationToken);

    public Task<AzureExtractorPackageProvenance?> TryGetStagedProvenanceByPackageIdAsync(
        ScopeContext scope,
        Guid packageId,
        CancellationToken cancellationToken = default) =>
        ReadProvenanceAsync(scope, runId: null, packageId, cancellationToken);

    private async Task<AzureExtractorPackageProvenance?> ReadProvenanceAsync(
        ScopeContext scope,
        Guid? runId,
        Guid? packageId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        const string scopedSelect = """
                           SELECT TOP (1)
                               PackageId,
                               SchemaVersion,
                               CollectionTimestampUtc,
                               CreatedUtc,
                               SubscriptionId,
                               OriginalFileName
                           FROM dbo.AzureExtractorPackages
                           WHERE TenantId = @TenantId
                               AND WorkspaceId = @WorkspaceId
                               AND ProjectId = @ProjectId
                           """;
        string sql = scopedSelect + (packageId.HasValue
            ? "\n    AND PackageId = @PackageId AND RunId IS NULL;"
            : "\n    AND RunId = @RunId ORDER BY CreatedUtc DESC;");

        using System.Data.IDbConnection conn =
            await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        Row? row = await conn.QuerySingleOrDefaultAsync<Row>(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId, scope.WorkspaceId, scope.ProjectId, RunId = runId, PackageId = packageId,
                },
                cancellationToken: cancellationToken));

        if (row is null || row.PackageId == Guid.Empty)

            return null;

        DateTime effectiveCreated = DateTime.SpecifyKind(row.CreatedUtc, DateTimeKind.Utc);

        DateTime? collectionUtc = row.CollectionTimestampUtc is null ? null : DateTime.SpecifyKind(row.CollectionTimestampUtc.Value, DateTimeKind.Utc);

        return new AzureExtractorPackageProvenance
        {
            PackageId = row.PackageId,
            SchemaVersion = row.SchemaVersion,
            CollectionTimestampUtc = collectionUtc,
            CreatedUtc = effectiveCreated,
            SubscriptionId = string.IsNullOrWhiteSpace(row.SubscriptionId) ? null : row.SubscriptionId,
            OriginalFileName = row.OriginalFileName ?? string.Empty,
        };
    }

    private sealed class Row

    {
        public Guid PackageId
        {
            get;
            init;
        }


        public int SchemaVersion
        {
            get;
            init;
        }


        public DateTime? CollectionTimestampUtc
        {
            get;
            init;
        }


        public DateTime CreatedUtc
        {
            get;
            init;
        }


        public string? SubscriptionId
        {
            get;
            init;
        }


        public string? OriginalFileName
        {
            get;
            init;
        }
    }
}
