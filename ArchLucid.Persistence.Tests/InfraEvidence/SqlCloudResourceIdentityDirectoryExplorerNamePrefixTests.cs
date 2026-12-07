using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class SqlCloudResourceIdentityDirectoryExplorerNamePrefixTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("gateway", "gateway")]
    [InlineData("  gateway  ", "gateway")]
    [InlineData("sa_1", "sa\\_1")]
    [InlineData("100%", "100\\%")]
    [InlineData("a\\b", "a\\\\b")]
    [InlineData("rg_[prod]", "rg\\_[[]prod]")]
    public void Normalize_escapes_like_wildcards_in_operator_name_prefix(string? input, string? expected)
    {
        SqlCloudResourceExplorerNamePrefix.Normalize(input).Should().Be(expected);
    }

    [Fact]
    public void ListForExplorer_binds_escaped_name_prefix_with_like_escape()
    {
        string source = ReadRepositorySource("SqlCloudResourceIdentityDirectory.cs");

        source.Should().Contain("SqlCloudResourceExplorerNamePrefix.Normalize",
            "GET /infra-evidence/cloud-resources?namePrefix= is operator-controlled and must not feed raw LIKE wildcards");
        source.Should().Contain("ESCAPE '\\'",
            "SQL Server has no default LIKE escape; escaped \\_ is still a wildcard without ESCAPE");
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
