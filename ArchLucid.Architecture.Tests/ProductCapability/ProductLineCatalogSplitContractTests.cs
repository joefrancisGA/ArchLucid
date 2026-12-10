using FluentAssertions;

namespace ArchLucid.Architecture.Tests.ProductCapability;

/// <summary>TB-2401 — integration contract published; physical DDL split gated.</summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ProductLineCatalogSplitContractTests
{
    [Fact]
    public void Integration_contract_markdown_and_json_exist()
    {
        File.Exists(ProductLineCatalogSplitContractPaths.ContractJsonPath).Should().BeTrue("TB-2401 contract JSON");
        File.Exists(ProductLineCatalogSplitContractPaths.ContractMarkdownPath).Should().BeTrue("TB-2401 named contract doc");
    }

    [Fact]
    public void Contract_phase_matches_authorization_flag_and_table_bands_are_unique()
    {
        ProductLineCatalogSplitContractDocument document = ProductLineCatalogSplitContractLoader.Load();

        document.Version.Should().BeGreaterThan(0);
        document.ContractId.Should().NotBeNullOrWhiteSpace();
        document.TableBands.Should().NotBeEmpty();
        document.TableBands.Select(band => band.BandId).Should().OnlyHaveUniqueItems();

        if (document.PhysicalCatalogSplitAuthorized)
        {
            document.Tb2401Phase.Should().Be("physical-split-authorized");
        }
        else
        {
            document.Tb2401Phase.Should().Be("integration-contract");
        }
    }

    [Fact]
    public void Migration_plan_never_authorizes_dual_write_foreign_keys()
    {
        ProductLineCatalogSplitContractDocument document = ProductLineCatalogSplitContractLoader.Load();

        document.MigrationPhases.Should().NotBeEmpty();
        document.MigrationPhases.Should().OnlyContain(phase => phase.DualWriteFk == false);
    }

    [Fact]
    public void Securenow_ddl_artifacts_match_physical_split_authorization()
    {
        ProductLineCatalogSplitContractDocument document = ProductLineCatalogSplitContractLoader.Load();

        if (document.PhysicalCatalogSplitAuthorized)
        {
            File.Exists(ProductLineCatalogSplitContractPaths.ProhibitedSecureNowDdlPath)
                .Should()
                .BeTrue("FND-197 requires ArchLucid.SecureNow.sql after authorization");

            Directory.Exists(ProductLineCatalogSplitContractPaths.ProhibitedSecureNowMigrationsRoot)
                .Should()
                .BeTrue("FND-197 requires Migrations/SecureNow after authorization");

            return;
        }

        File.Exists(ProductLineCatalogSplitContractPaths.ProhibitedSecureNowDdlPath)
            .Should()
            .BeFalse("ArchLucid.SecureNow.sql requires physicalCatalogSplitAuthorized");

        Directory.Exists(ProductLineCatalogSplitContractPaths.ProhibitedSecureNowMigrationsRoot)
            .Should()
            .BeFalse("Migrations/SecureNow requires physicalCatalogSplitAuthorized");
    }

    [Fact]
    public void Authorized_split_securenow_ddl_has_no_cross_catalog_foreign_keys()
    {
        ProductLineCatalogSplitContractDocument document = ProductLineCatalogSplitContractLoader.Load();

        if (!document.PhysicalCatalogSplitAuthorized)
            return;

        string ddl = File.ReadAllText(ProductLineCatalogSplitContractPaths.ProhibitedSecureNowDdlPath);
        ddl.Should().NotContain("REFERENCES dbo.Runs", "cross-catalog FK");
        ddl.Should().NotContain("REFERENCES dbo.AzureInventorySnapshots", "cross-catalog FK");
        ddl.Should().NotContain("REFERENCES dbo.AzureInventoryBaselines", "cross-catalog FK");
    }
}
