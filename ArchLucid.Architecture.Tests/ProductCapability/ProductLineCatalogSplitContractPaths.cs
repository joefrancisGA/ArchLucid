namespace ArchLucid.Architecture.Tests.ProductCapability;

/// <summary>Repo paths for the TB-2401 product-line catalog integration contract.</summary>
internal static class ProductLineCatalogSplitContractPaths
{
    internal static string ContractJsonPath =>
        Path.Combine(RepoRoot, "docs", "architecture", "data", "product-line-catalog-split-contract.json");

    internal static string ContractMarkdownPath =>
        Path.Combine(RepoRoot, "docs", "architecture", "PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md");

    internal static string ProhibitedSecureNowDdlPath =>
        Path.Combine(RepoRoot, "ArchLucid.Persistence", "Scripts", "ArchLucid.SecureNow.sql");

    internal static string ProhibitedSecureNowMigrationsRoot =>
        Path.Combine(RepoRoot, "ArchLucid.Persistence", "Migrations", "SecureNow");

    internal static string RepoRoot => ProductCapabilityMapPaths.RepoRoot;
}