namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>
///     Shared SQL shapes for Azure extractor package persistence. Kept as constants so
///     authorization-sensitive download queries can be locked by unit tests without SQL Server.
/// </summary>
public static class AzureExtractorPackageRepositoryCore
{
    public const string DownloadByPackageIdSelectSql = """
        SELECT PackageId, RunId, OriginalFileName, PackageBytes
        FROM dbo.AzureExtractorPackages
        WHERE TenantId = @TenantId
            AND WorkspaceId = @WorkspaceId
            AND ProjectId = @ProjectId
            AND PackageId = @PackageId;
        """;
}
