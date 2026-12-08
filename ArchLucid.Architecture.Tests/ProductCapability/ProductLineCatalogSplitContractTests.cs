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
    public void Contract_requires_integration_phase_and_unique_table_bands()
    {
        ProductLineCatalogSplitContractDocument document = ProductLineCatalogSplitContractLoader.Load();

        document.Version.Should().BeGreaterThan(0);
        document.ContractId.Should().NotBeNullOrWhiteSpace();
        document.Tb2401Phase.Should().Be("integration-contract");
        document.TableBands.Should().NotBeEmpty();
        document.TableBands.Select(band => band.BandId).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Migration_plan_never_authorizes_dual_write_foreign_keys()
    {
        ProductLineCatalogSplitContractDocument document = ProductLineCatalogSplitContractLoader.Load();

        document.MigrationPhases.Should().NotBeEmpty();
        document.MigrationPhases.Should().OnlyContain(phase => phase.DualWriteFk == false);
    }

    [Fact]
    public void Prohibited_securenow_ddl_absent_until_physical_split_authorized()
    {
        ProductLineCatalogSplitContractDocument document = ProductLineCatalogSplitContractLoader.Load();

        if (document.PhysicalCatalogSplitAuthorized)
        {
            return;
        }

        File.Exists(ProductLineCatalogSplitContractPaths.ProhibitedSecureNowDdlPath)
            .Should()
            .BeFalse("ArchLucid.SecureNow.sql requires physicalCatalogSplitAuthorized");

        Directory.Exists(ProductLineCatalogSplitContractPaths.ProhibitedSecureNowMigrationsRoot)
            .Should()
            .BeFalse("Migrations/SecureNow requires physicalCatalogSplitAuthorized");
    }
}
