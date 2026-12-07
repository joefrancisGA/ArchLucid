using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Data.Repositories;

/// <summary>
///     FND-177: lock the Azure extractor package download query shape so payload bytes are
///     selected only with exact tenant/workspace/project and package identity predicates.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureExtractorPackageDownloadSqlShapeTests
{
    [Fact]
    public void DownloadByPackageId_applies_all_exact_scope_and_identity_predicates_to_payload_query()
    {
        string[] sqlTokens = AzureExtractorPackageRepositoryCore.DownloadByPackageIdSelectSql
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string normalized = string.Join(" ", sqlTokens);
        const string Expected = "SELECT PackageId, RunId, OriginalFileName, PackageBytes "
            + "FROM dbo.AzureExtractorPackages WHERE TenantId = @TenantId "
            + "AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId "
            + "AND PackageId = @PackageId;";

        normalized.Should().Be(Expected);
    }
}
