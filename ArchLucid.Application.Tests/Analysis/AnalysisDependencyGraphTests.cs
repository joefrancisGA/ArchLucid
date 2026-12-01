using System.Security.Cryptography;
using System.Text;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Analysis;
using ArchLucid.Decisioning.Services;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AnalysisDependencyGraphTests
{
    [Fact]
    public void Changed_stage_invalidates_a_diamond_in_dependency_order_once()
    {
        AnalysisDependencyGraph graph = new("diamond/v1",
            new("join", ["join_input"], "left", "right"),
            new("unrelated", ["other"]),
            new("right", ["right_input"], "root"),
            new("left", ["left_input"], "root"),
            new("root", ["root_input"]));

        var plan = graph.Plan(new Dictionary<string, AnalysisDependencyDecision>
        {
            ["root"] = new(AnalysisDependencyAction.Recompute, "stale_dependencies"),
        });

        Assert.Equal(["root", "left", "right", "join", "unrelated"], graph.Order);
        Assert.Equal(AnalysisDependencyAction.Recompute, plan["join"].Action);
        Assert.Equal("upstream_invalidated", plan["join"].Reason);
        Assert.Equal(AnalysisDependencyAction.Reuse, plan["unrelated"].Action);
    }

    [Fact]
    public void Failed_upstream_blocks_dependents_without_blocking_other_work()
    {
        var graph = AnalysisDependencyGraphs.SecureFull;
        var plan = graph.Plan(new Dictionary<string, AnalysisDependencyDecision>
        {
            ["securenow.privilege"] = new(AnalysisDependencyAction.Blocked, "incomplete_engine_coverage"),
        });

        Assert.Equal(AnalysisDependencyAction.Blocked, plan["securenow.toxic"].Action);
        Assert.Equal(AnalysisDependencyAction.Blocked, plan[AnalysisDependencyGraphs.Job].Action);
        Assert.Equal(AnalysisDependencyAction.Reuse, plan["securenow.reachability"].Action);
        Assert.Equal(AnalysisDependencyAction.Reuse, plan["securenow.capability_flow"].Action);
    }

    [Fact]
    public void Ranking_policy_change_does_not_invalidate_verified_paths_in_either_route()
    {
        foreach (var graph in new[] { AnalysisDependencyGraphs.SecureFull, AnalysisDependencyGraphs.SecureCarry })
        {
            var plan = graph.Plan(new Dictionary<string, AnalysisDependencyDecision>
            {
                ["securenow.ranking"] = new(AnalysisDependencyAction.Recompute, "stale_dependencies"),
            });

            Assert.Equal(AnalysisDependencyAction.Recompute, plan["securenow.cut_point"].Action);
            Assert.Equal(AnalysisDependencyAction.Recompute, plan[AnalysisDependencyGraphs.Job].Action);
            Assert.Equal(AnalysisDependencyAction.Reuse, plan["securenow.drift"].Action);
            Assert.Equal(AnalysisDependencyAction.Reuse, plan[AnalysisDependencyGraphs.Plan].Action);
        }

        Assert.DoesNotContain("securenow.privilege", AnalysisDependencyGraphs.SecureCarry.Order);
    }

    [Fact]
    public void Authority_policy_pin_change_keeps_context_witness_but_invalidates_graph_findings_and_publication()
    {
        var scope = Scope();
        Guid run = Guid.NewGuid();
        var previous = Bind("pinned-policy-v1");
        var replay = Bind("pinned-policy-v1");
        var updated = Bind("pinned-policy-v2");

        Assert.Equal(previous.ToArray(), replay.ToArray());
        Assert.Equal(previous[AuthorityPipelineStageNames.ContextIngestion], updated[AuthorityPipelineStageNames.ContextIngestion]);
        foreach (string stage in new[]
                 {
                     AuthorityPipelineStageNames.Graph, AuthorityPipelineStageNames.Findings, AnalysisDependencyGraphs.AuthorityPublish,
                 })
        {
            Assert.NotEqual(previous[stage], updated[stage]);
        }

        Dictionary<string, string> Bind(string policy)
        {
            var execution = new AnalysisDependencyExecution(AnalysisDependencyGraphs.Authority, scope, run);
            Dictionary<string, string> versions = new(StringComparer.Ordinal);
            RunRecord header = new()
            {
                RunId = run,
                PinnedPolicyPackIdsHashSha256 = Digest(policy),
                PinnedEvidencePackagePinsHashSha256 = Digest("fixed-evidence"),
                PinnedArchitectureVersionContentHashSha256 = Digest("fixed-architecture"),
                PinnedKnowledgeModelContentHashSha256 = Digest("fixed-knowledge"),
                EngineProvenanceJson = "{}",
            };
            foreach (string stage in execution.Order)
            {
                var binding = AuthorityRecoveryPipeline.BindStageInputs(execution, stage, "fixed-request-and-engine",
                    "fixed-effective-configuration", header);

                Assert.Null(binding.MissingStage);
                versions.Add(stage, binding.InputVersion);
                execution.Record(stage, binding.InputVersion, $"same-output:{stage}", 1);
            }

            return versions;
        }

        static byte[] Digest(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
    }

    [Fact]
    public async Task Policy_only_replay_matches_clean_policy_coverage_and_keeps_prior_output()
    {
        var scope = Scope();
        Guid runId = Guid.NewGuid();
        const string resourceA = "storage-primary";
        const string resourceB = "storage-secondary";
        const string policyNode = "storage-policy";
        var witness = (Context: "fixed-intake", Evidence: SHA256.HashData("same-evidence"u8));
        var checkpoints = new Dictionary<string, (string Version, string Output)>(StringComparer.Ordinal);
        var first = await ExecuteAsync("v1", [resourceA, resourceB]);
        var priorOutput = checkpoints[AnalysisDependencyGraphs.AuthorityPublish];
        var incremental = await ExecuteAsync("v2", [resourceA]);
        var clean = await ExecuteAsync("v2", [resourceA], allowReuse: false);

        Assert.Equal("covered", first.Outcome);
        Assert.Equal("uncovered:storage-secondary", incremental.Outcome);
        Assert.Equal(clean.Outcome, incremental.Outcome);
        Assert.Equal([AuthorityPipelineStageNames.ContextIngestion], incremental.Reused);
        Assert.Empty(clean.Reused);
        Assert.Equal(first.Outcome, priorOutput.Output);
        Assert.NotEqual(priorOutput, checkpoints[AnalysisDependencyGraphs.AuthorityPublish]);

        async Task<(string Outcome, string[] Reused)> ExecuteAsync(
            string policyVersion, string[] covered, bool allowReuse = true)
        {
            var engine = new PolicyCoverageFindingEngine(new GraphCoverageAnalyzer());
            var planner = new AnalysisDependencyExecution(AnalysisDependencyGraphs.Authority, scope, runId);
            RunRecord header = new()
            {
                RunId = runId,
                PinnedPolicyPackIdsHashSha256 = SHA256.HashData(Encoding.UTF8.GetBytes(policyVersion)),
                PinnedEvidencePackagePinsHashSha256 = witness.Evidence,
            };
            List<string> reused = [];
            string coverage = string.Empty;
            foreach (string stage in planner.Order)
            {
                var binding = AuthorityRecoveryPipeline.BindStageInputs(planner, stage, "same-request", "same-configuration", header);
                Assert.Null(binding.MissingStage);
                bool found = checkpoints.TryGetValue(stage, out var previous);
                bool reuse = allowReuse && found &&
                    previous.Version == binding.InputVersion;
                if (reuse)
                    reused.Add(stage);

                string output = reuse ? previous.Output! : stage switch
                {
                    AuthorityPipelineStageNames.ContextIngestion => witness.Context,
                    AuthorityPipelineStageNames.Graph => string.Join(',', covered),
                    AuthorityPipelineStageNames.Findings => coverage = await EvaluatePolicyAsync(engine, covered),
                    AnalysisDependencyGraphs.AuthorityPublish => coverage,
                    _ => throw new InvalidOperationException(stage),
                };
                if (stage == AuthorityPipelineStageNames.Findings)
                    coverage = output;

                if (allowReuse)
                    checkpoints[stage] = (binding.InputVersion, output);
                planner.Record(stage, binding.InputVersion, output, 1);
            }

            return (coverage, reused.ToArray());
        }

        static async Task<string> EvaluatePolicyAsync(PolicyCoverageFindingEngine engine, string[] covered)
        {
            GraphSnapshot graph = new()
            {
                Nodes =
                [
                    new() { NodeId = resourceA, Label = resourceA, NodeType = GraphNodeTypes.TopologyResource },
                    new() { NodeId = resourceB, Label = resourceB, NodeType = GraphNodeTypes.TopologyResource },
                    new() { NodeId = policyNode, Label = policyNode, NodeType = GraphNodeTypes.PolicyControl },
                ],
                Edges = covered.Select(resource => new GraphEdge
                {
                    FromNodeId = policyNode, ToNodeId = resource, EdgeType = GraphEdgeTypes.AppliesTo, Weight = 1,
                }).ToList(),
            };
            IReadOnlyList<Finding> result = await engine.AnalyzeAsync(graph, null, CancellationToken.None);
            if (result.Count == 0)
                return "covered";
            var payload = Assert.IsType<PolicyCoverageFindingPayload>(Assert.Single(result).Payload);
            return "uncovered:" + string.Join(',', payload.UncoveredResources.Order(StringComparer.Ordinal));
        }
    }

    [Fact]
    public void Unknown_seeds_trigger_wider_invalidation_and_bad_topologies_are_rejected()
    {
        var graph = AnalysisDependencyGraphs.Authority;
        var plan = graph.Plan(new Dictionary<string, AnalysisDependencyDecision>
        {
            ["unclassified_input"] = new(AnalysisDependencyAction.Recompute, "stale_dependencies"),
        });

        Assert.All(plan.Values, decision => Assert.Equal(AnalysisDependencyAction.Recompute, decision.Action));
        Assert.Throws<ArgumentException>(() => new AnalysisDependencyGraph("bad", new AnalysisDependencyStage("first", [], "missing")));
        Assert.Throws<ArgumentException>(() => new AnalysisDependencyGraph("cycle", new("first", [], "second"),
            new("second", [], "first")));
    }

    [Fact]
    public void Missing_prerequisite_is_only_observed_in_shadow_and_blocks_in_enforce()
    {
        var execution = new AnalysisDependencyExecution(AnalysisDependencyGraphs.Authority, Scope(), Guid.NewGuid());
        const string stage = AuthorityPipelineStageNames.Findings;
        var binding = execution.Bind(stage, "same-input");

        Assert.Equal("context_ingestion", binding.MissingStage);
        Assert.Equal(AnalysisDependencyAction.Blocked, execution.Observe(stage, binding, null, true, false, NullLogger.Instance).Action);
        var failure = Assert.Throws<AnalysisDependencyRejectionException>(() =>
            execution.Observe(stage, binding, null, true, true, NullLogger.Instance));
        Assert.Equal("incomplete_engine_coverage", failure.Reason);
    }

    [Fact]
    public void Exact_bindings_change_across_graph_versions_attempts_runs_and_projects()
    {
        var scope = Scope();
        var sameTenantOtherProject = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid());
        Guid run = Guid.NewGuid();
        var first = new AnalysisDependencyGraph("one", new("a", ["policy"]), new("b", ["config"], "a"));
        var second = new AnalysisDependencyGraph("two", new("a", ["policy"]), new("b", ["config"], "a"));
        string baseline = Bind(first, scope, run, 1);

        Assert.Equal(baseline, Bind(first, scope, run, 1));
        Assert.NotEqual(baseline, Bind(first, scope, run, 2));
        Assert.NotEqual(baseline, Bind(first, sameTenantOtherProject, run, 1));
        Assert.NotEqual(baseline, Bind(first, scope, Guid.NewGuid(), 1));
        Assert.NotEqual(baseline, Bind(second, scope, run, 1));

        static string Bind(AnalysisDependencyGraph graph, ProjectScopeKey scope, Guid run, long fence)
        {
            var execution = new AnalysisDependencyExecution(graph, scope, run);
            execution.Record("a", "same-version", "same-result", fence);
            return execution.Bind("b", "same-input").InputVersion;
        }
    }

    private static ProjectScopeKey Scope() => ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
}
