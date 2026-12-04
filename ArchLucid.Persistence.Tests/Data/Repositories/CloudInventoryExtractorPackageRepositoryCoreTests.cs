using ArchLucid.Contracts.Common;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Data.Repositories;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CloudInventoryExtractorPackageRepositoryCoreTests
{
    [Theory]
    [InlineData(CloudProvider.Aws, true)]
    [InlineData(CloudProvider.Gcp, true)]
    [InlineData(CloudProvider.Azure, false)]
    public void IsSupportedProvider_limits_to_aws_and_gcp(CloudProvider provider, bool expected)
    {
        CloudInventoryExtractorPackageRepositoryCore.IsSupportedProvider(provider).Should().Be(expected);
    }

    [Fact]
    public void MapDownload_returns_null_for_empty_package_id()
    {
        CloudInventoryExtractorPackageDownloadRow row = new() { PackageId = Guid.Empty };

        CloudInventoryExtractorPackageRepositoryCore.MapDownload(row).Should().BeNull();
    }

    [Theory]
    [InlineData(CloudInventoryExtractorPackageRepositoryCore.LatestProvenanceByRunSelectSql)]
    [InlineData(CloudInventoryExtractorPackageRepositoryCore.LatestDownloadInScopeSelectSql)]
    public void Latest_package_queries_break_timestamp_ties_by_package_id(string sql)
    {
        sql.Should().Contain("ORDER BY CreatedUtc DESC, PackageId DESC;");
    }

    [Fact]
    public void DownloadByPackageId_applies_all_exact_scope_and_identity_predicates_to_payload_query()
    {
        string[] sqlTokens = CloudInventoryExtractorPackageRepositoryCore.DownloadByPackageIdSelectSql
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string normalized = string.Join(" ", sqlTokens);
        const string Expected = "SELECT PackageId, RunId, OriginalFileName, PackageBytes "
            + "FROM dbo.CloudInventoryExtractorPackages WHERE TenantId = @TenantId "
            + "AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId "
            + "AND CloudProvider = @CloudProvider AND PackageId = @PackageId;";
        normalized.Should().Be(Expected);
    }

    [Fact]
    public void NormalizeCollectionTimestampUtc_specifies_utc_kind()
    {
        DateTime local = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Unspecified);

        DateTime? normalized = CloudInventoryExtractorPackageRepositoryCore.NormalizeCollectionTimestampUtc(local);

        normalized.Should().NotBeNull();
        normalized!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }
}
