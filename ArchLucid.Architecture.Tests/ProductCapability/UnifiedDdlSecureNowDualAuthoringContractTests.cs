using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace ArchLucid.Architecture.Tests.ProductCapability;

/// <summary>
///     During phase 3 dual-authoring, operator tables exist in both unified and SecureNow consolidated DDL until band removal.
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class UnifiedDdlSecureNowDualAuthoringContractTests
{
    private static readonly Regex CreateTableRegex = new(
        @"CREATE\s+TABLE\s+(?<name>dbo\.\w+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    [Fact]
    public void Operator_bootstrap_tables_exist_in_both_consolidated_ddl_files()
    {
        string inventoryPath = Path.Combine(
            ProductLineCatalogSplitContractPaths.RepoRoot,
            "docs",
            "architecture",
            "data",
            "fnd197-securenow-operator-tables.v1.json");

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(inventoryPath));
        JsonElement dualAuthoring = document.RootElement.GetProperty("unifiedCatalogDualAuthoringTables");
        JsonElement bootstrap = document.RootElement.GetProperty("greenfieldBootstrapTables");

        string unifiedPath = Path.Combine(
            ProductLineCatalogSplitContractPaths.RepoRoot,
            "ArchLucid.Persistence",
            "Scripts",
            "ArchLucid.sql");
        string secureNowPath = ProductLineCatalogSplitContractPaths.ProhibitedSecureNowDdlPath;

        string unifiedDdl = File.ReadAllText(unifiedPath);
        string secureNowDdl = File.ReadAllText(secureNowPath);

        HashSet<string> unifiedTables = CreateTableRegex.Matches(unifiedDdl)
            .Select(match => match.Groups["name"].Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> secureNowTables = CreateTableRegex.Matches(secureNowDdl)
            .Select(match => match.Groups["name"].Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (JsonElement tableElement in dualAuthoring.EnumerateArray())
        {
            string table = tableElement.GetString()!;

            unifiedTables.Should().Contain(table, "unified ArchLucid.sql still hosts operator band until cutover migration");
            secureNowTables.Should().Contain(table, "ArchLucid.SecureNow.sql must bootstrap the same operator tables");
        }

        foreach (JsonElement row in bootstrap.EnumerateArray())
        {
            string table = row.GetProperty("table").GetString()!;
            secureNowTables.Should().Contain(table, "every bootstrap operator table must exist in ArchLucid.SecureNow.sql");
        }
    }
}