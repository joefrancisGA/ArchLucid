using FluentAssertions;

namespace ArchLucid.Architecture.Tests.ProductCapability;

/// <summary>FND-197 — SecureNow consolidated DDL must not reference authority runs via FK.</summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowCatalogDdlContractTests
{
    [Fact]
    public void Securenow_consolidated_ddl_has_no_foreign_key_to_dbo_runs()
    {
        string path = ProductLineCatalogSplitContractPaths.ProhibitedSecureNowDdlPath;
        File.Exists(path).Should().BeTrue();
        string ddl = File.ReadAllText(path);
        ddl.Should().NotContain("REFERENCES dbo.Runs", "cross-catalog FK to authority Runs is prohibited");
        ddl.Should().NotContain("REFERENCES [dbo].[Runs]", "cross-catalog FK to authority Runs is prohibited");
    }
}