using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace ArchLucid.Architecture.Tests.ProductCapability;

/// <summary>FND-197 — SecureNow operator tables in manifest must exist in consolidated SecureNow DDL.</summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowOperatorTableInventoryTests
{
    private static readonly Regex CreateTableRegex = new(
        @"CREATE\s+TABLE\s+(?<name>dbo\.\w+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    [Fact]
    public void Securenow_operator_manifest_tables_are_declared_in_consolidated_securenow_ddl()
    {
        string inventoryPath = Path.Combine(
            ProductLineCatalogSplitContractPaths.RepoRoot,
            "docs",
            "architecture",
            "data",
            "fnd197-securenow-operator-tables.v1.json");

        File.Exists(inventoryPath).Should().BeTrue();
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(inventoryPath));
        JsonElement bootstrap = document.RootElement.GetProperty("greenfieldBootstrapTables");

        string ddlPath = ProductLineCatalogSplitContractPaths.ProhibitedSecureNowDdlPath;
        string ddl = File.ReadAllText(ddlPath);
        IReadOnlyList<string> createdTables = CreateTableRegex.Matches(ddl)
            .Select(match => match.Groups["name"].Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (JsonElement row in bootstrap.EnumerateArray())
        {
            string table = row.GetProperty("table").GetString()!;
            createdTables.Should().Contain(table, $"ArchLucid.SecureNow.sql must CREATE {table}");
        }
    }
}