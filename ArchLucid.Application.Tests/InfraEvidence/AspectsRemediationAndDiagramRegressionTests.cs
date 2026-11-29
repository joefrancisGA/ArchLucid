using System.Text.Json;

using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Serialization;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AspectsRemediationAndDiagramRegressionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Reads_saved_pattern_content_in_current_and_legacy_formats(bool useCurrentFormat)
    {
        RemediationPatternVersionContent content = new()
        {
            ControlObjective = "Restrict inbound access",
            Execution = new RemediationPatternExecutionDefinition
            {
                RunbookRef = "runbook-17",
                VerificationQueries = ["snapshot.resource.present"],
            },
            Rollback = new RemediationPatternRollbackDefinition { RunbookRef = "rollback-17" },
        };
        string json = useCurrentFormat
            ? JsonSerializer.Serialize(content, AuditJsonSerializationOptions.Instance)
            : JsonSerializer.Serialize(content);
        RemediationPatternVersionRecord version = new() { ContentJson = json };

        Assert.True(RemediationInstanceGuard.TryParsePatternContent(version, out RemediationPatternVersionContent? parsed, out string? error));
        Assert.Null(error);
        Assert.NotNull(parsed);
        Assert.Equal(content.ControlObjective, parsed.ControlObjective);
        Assert.NotNull(parsed.Execution);
        Assert.Equal("runbook-17", parsed.Execution.RunbookRef);
        Assert.Equal(new[] { "snapshot.resource.present" }, parsed.Execution.VerificationQueries);
        Assert.True(RemediationInstanceGuard.HasRollbackDefinition(parsed));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{")]
    public void Continues_to_reject_missing_or_malformed_pattern_objects(string json)
    {
        RemediationPatternVersionRecord version = new() { ContentJson = json };

        Assert.False(RemediationInstanceGuard.TryParsePatternContent(version, out RemediationPatternVersionContent? parsed, out _));
        Assert.Null(parsed);
    }

    [Theory]
    [InlineData("likely · in", null, false, 1)]
    [InlineData(" Likely In ", null, false, 1)]
    [InlineData("likely-in", null, false, 1)]
    [InlineData(null, GraphEdgeInferenceSources.InventoryResourceGroupCollocation, false, 1)]
    [InlineData("likely binding", null, false, 0)]
    [InlineData("highly likely within region", null, false, 0)]
    [InlineData("likely · in", GraphEdgeInferenceSources.InventoryResourceGroupCollocation, true, 0)]
    public void Counts_only_visible_edges_with_the_collocation_source_or_label(
        string? label,
        string? source,
        bool isLayoutOnly,
        int expectedCount)
    {
        DiagramAst ast = new()
        {
            Nodes = [new() { NodeId = "source" }, new() { NodeId = "destination" }],
            Edges =
            [
                new()
                {
                    FromNodeId = "source",
                    ToNodeId = "destination",
                    Label = label!,
                    InferenceSource = source,
                    IsLayoutOnly = isLayoutOnly,
                },
            ],
        };

        InfraEvidenceMermaidCompletenessSummary? summary = InfraEvidenceMermaidCompletenessSummaryBuilder.Build("full", ast, []);

        Assert.NotNull(summary);
        Assert.Equal(expectedCount, summary.LikelyInCollocationEdgeCount);
    }
}
