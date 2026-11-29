using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Application.Common.Analysis;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Moq;

namespace ArchLucid.Application.Tests.Analysis.HistoricalImpact;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AuthorityHistoricalGraphEvidenceTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Local_digests_are_verified_only_with_the_current_scoped_output_and_exact_parent_fence(
        bool replaceParent, bool changeProject)
    {
        var key = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid run = Guid.NewGuid();
        var graph = AuthorityDependencyGraph.Definition;
        var planner = new AnalysisDependencyExecution(graph, key, run);
        string contextOutput = Guid.NewGuid().ToString("D");
        string graphOutput = Guid.NewGuid().ToString("D");
        var context = planner.BindInputs("context_ingestion", new { Configuration = "context.config" });
        planner.Record("context_ingestion", context.InputVersion, contextOutput, 1);
        var binding = planner.BindInputs("graph", new { Configuration = "graph.config" });
        var row = new AuthorityHistoricalGraphEvidence.Witness("authority", run, "graph", graph.Version,
            binding.LocalWitness, binding.LocalInputs!.ToArray(), binding.InputVersion, binding.Upstream.ToArray(),
            AnalysisDependencyFingerprint.Digest(graphOutput), 2);
        var claims = new Dictionary<string, AnalysisRecoveryClaim>
        {
            ["context_ingestion"] = new()
            {
                InputVersion = context.InputVersion, ResultReference = contextOutput, Fence = replaceParent ? 3 : 1, State = "succeeded"
            },
            ["graph"] = new() { InputVersion = binding.InputVersion, ResultReference = graphOutput, Fence = 2, State = "succeeded" }
        };
        Mock<IAuditRepository> audit = new(MockBehavior.Strict);
        audit.Setup(repo => repo.GetFilteredAsync(key.TenantId, key.WorkspaceId, key.ProjectId,
                It.Is<AuditEventFilter>(f => f.RunId == run && f.IncludeDataJson), CancellationToken.None))
            .ReturnsAsync([new AuditEvent
            {
                TenantId = key.TenantId, WorkspaceId = key.WorkspaceId,
                ProjectId = changeProject ? Guid.NewGuid() : key.ProjectId,
                RunId = run, ActorUserId = "system.analysis-recovery",
                EventType = AuditEventTypes.AnalyticalDependencyCheckpointRecorded,
                DataJson = JsonSerializer.Serialize(row)
            }]);

        var result = await AuthorityHistoricalGraphEvidence.ReadAsync(audit.Object, key, run, claims, CancellationToken.None);

        if (replaceParent || changeProject)
            Assert.Empty(result);
        else
            Assert.Equal(AnalysisDependencyFingerprint.Digest("graph.config"), Assert.Single(result["graph"]).Value);
    }
}
