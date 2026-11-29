using ArchLucid.Application.Common.Analysis;

namespace ArchLucid.Application.Runs.Orchestration.Pipeline;

/// <summary>Authority dependencies from ingestion through publication.</summary>
internal static class AuthorityDependencyGraph
{
    internal const string Publish = "seal_and_publish";

    internal static AnalysisDependencyGraph Definition { get; } = new("authority/v1",
        new(AuthorityPipelineStageNames.ContextIngestion, ["request", "engine", "configuration"]),
        new(AuthorityPipelineStageNames.Graph, ["evidence", "architecture", "knowledge", "configuration"],
            AuthorityPipelineStageNames.ContextIngestion),
        new(AuthorityPipelineStageNames.Findings, ["policy", "evidence", "engine", "configuration", "agent_results"],
            AuthorityPipelineStageNames.ContextIngestion, AuthorityPipelineStageNames.Graph),
        new(Publish, ["publication_policy", "engine", "configuration"],
            AuthorityPipelineStageNames.ContextIngestion, AuthorityPipelineStageNames.Graph, AuthorityPipelineStageNames.Findings));
}
