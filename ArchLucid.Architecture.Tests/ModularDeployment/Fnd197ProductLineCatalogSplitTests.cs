using System.Text.Json;

using FluentAssertions;

namespace ArchLucid.Architecture.Tests.ModularDeployment;

[Trait("Suite", "Architecture")]
public sealed class Fnd197ProductLineCatalogSplitTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public void Securenow_table_manifest_lists_plane_and_required_artifacts()
    {
        string path = GetRepoPath("docs/architecture/data/product-line-catalog-securenow-tables.v1.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

        document.RootElement.GetProperty("tables").GetArrayLength().Should().BeGreaterThan(5);
        document.RootElement.GetProperty("migrationRoot").GetString().Should().Contain("Migrations/SecureNow");
        File.Exists(GetRepoPath("ArchLucid.Persistence/Scripts/ArchLucid.SecureNow.sql")).Should().BeTrue();
        Directory.Exists(GetRepoPath("ArchLucid.Persistence/Migrations/SecureNow")).Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Contract_json_authorizes_physical_split()
    {
        using JsonDocument document = JsonDocument.Parse(
            File.ReadAllText(GetRepoPath("docs/architecture/data/product-line-catalog-split-contract.json")));

        document.RootElement.GetProperty("physicalCatalogSplitAuthorized").GetBoolean().Should().BeTrue();
    }

    private static string GetRepoPath(string relativePath) =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", relativePath));
}