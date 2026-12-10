using System.Text.RegularExpressions;
using FluentAssertions;

namespace ArchLucid.Architecture.Tests.ProductCapability;

/// <summary>FND-197 — inventory of dbo.Runs FK constraints in unified tenant DDL (authority coupling).</summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ArchLucidRunsForeignKeyInventoryTests
{
    private static readonly Regex ForeignKeyToRunsRegex = new(
        @"CONSTRAINT\s+(?<fk>FK_\w+)\s+FOREIGN\s+KEY[^;]*REFERENCES\s+dbo\.Runs",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    /// <summary>
    ///     Stable set for phase 3 FK teardown planning. Update only when ArchLucid.sql constraints change.
    /// </summary>
    private static readonly HashSet<string> ExpectedRunsForeignKeyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "FK_ComparisonRecords_Runs_LeftRunIdGuid",
        "FK_ComparisonRecords_Runs_RightRunIdGuid",
        "FK_AzureExtractorPackages_Runs",
        "FK_CloudInventoryExtractorPackages_Runs",
        "FK_ContextSnapshots_Runs_RunId",
        "FK_GraphSnapshots_Runs_RunId",
        "FK_FindingsSnapshots_Runs_RunId",
        "FK_DecisioningTraces_Runs_RunId",
        "FK_AgentTasks_Runs_RunId",
        "FK_AgentResults_Runs_RunId",
        "FK_AgentEvidencePackages_Runs_RunId",
        "FK_AgentExecutionTraces_Runs_RunId",
        "FK_GoldenManifests_Runs_RunId",
        "FK_ArtifactBundles_Runs_RunId",
        "FK_ArchitectureRunIdempotency_Runs_RunId",
        "FK_CommitRunIdempotency_Runs_RunId",
        "FK_IntegrationEventOutbox_Runs_RunId",
        "FK_RetrievalIndexingOutbox_Runs_RunId",
        "FK_AuthorityPipelineWorkOutbox_Runs_RunId",
        "FK_AlertRecords_Runs_RunId",
        "FK_AlertRecords_Runs_ComparedToRunId",
        "FK_AuditEvents_Runs_RunId",
        "FK_RecommendationRecords_Runs_RunId",
        "FK_RecommendationRecords_Runs_ComparedToRunId",
        "FK_ProvenanceSnapshots_Runs",
        "FK_RunTelemetry_Runs",
        "FK_RunStageOutcomes_Runs_RunId",
    };

    [Fact]
    public void Unified_archlucid_ddl_runs_foreign_keys_match_inventory()
    {
        string unifiedPath = Path.Combine(
            ProductLineCatalogSplitContractPaths.RepoRoot,
            "ArchLucid.Persistence",
            "Scripts",
            "ArchLucid.sql");

        File.Exists(unifiedPath).Should().BeTrue();
        string ddl = File.ReadAllText(unifiedPath);

        HashSet<string> found = ForeignKeyToRunsRegex.Matches(ddl)
            .Select(match => match.Groups["fk"].Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        found.Should().BeEquivalentTo(ExpectedRunsForeignKeyNames);
    }
}