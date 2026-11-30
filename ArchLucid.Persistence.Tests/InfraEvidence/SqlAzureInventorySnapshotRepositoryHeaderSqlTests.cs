using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class SqlAzureInventorySnapshotRepositoryHeaderSqlTests
{
    [Theory]
    [InlineData("SqlAzureInventorySnapshotRepository.Read.cs")]
    [InlineData("SqlAzureInventorySnapshotRepository.AdvisoryTerraformSlice.cs")]
    public void Snapshot_detail_batches_stop_at_the_scoped_header_before_selecting_evidence(string fileName)
    {
        string readSource = ReadRepositorySource(fileName);
        string mainSource = ReadRepositorySource("SqlAzureInventorySnapshotRepository.cs");
        string headerSource = ReadRepositorySource("SqlAzureInventorySnapshotRepository.HeaderSql.cs");

        readSource.Should().Contain("{ScopedSnapshotHeaderAndGuardSql}");
        readSource.IndexOf("{ScopedSnapshotHeaderAndGuardSql}", StringComparison.Ordinal)
            .Should().BeLessThan(readSource.IndexOf("FROM dbo.AzureInventoryResources", StringComparison.Ordinal));
        headerSource.Should().Contain("{SnapshotHeaderSelectSql};", "the guard must reuse the full scoped lookup")
            .And.Contain("IF @@ROWCOUNT = 0 RETURN;", "the batch must not read child rows after a scoped miss");
        mainSource.Should().Contain("SnapshotHeaderSelectSql");
    }

    private static string ReadRepositorySource(string fileName)
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "ArchLucid.Persistence",
            "InfraEvidence",
            fileName);

        return File.ReadAllText(Path.GetFullPath(path));
    }
}
