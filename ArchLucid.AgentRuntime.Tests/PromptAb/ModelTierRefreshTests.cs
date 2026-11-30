using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.GoldenCorpus;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ModelTierRefreshTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_matched_run_requires_observed_model_pins_and_identical_rendered_prompts(bool modelDrifts)
    {
        ModelTierRefreshPlan plan = Plan();
        GoldenCohortItem item = new() { Id = "gc-001", Title = "Synthetic model comparison" };
        GoldenCohortDocument cohort = new() { Items = [item] };
        string golden = Path.Combine(AppContext.BaseDirectory, "Fixtures", "GoldenAgentResults", "golden-agent-result-valid.json");
        JsonNode artifact = JsonNode.Parse(await File.ReadAllTextAsync(golden))!;
        artifact["runId"] = PromptAbHashes.StableRunId(item.Id);
        artifact["taskId"] = "task-topology";
        string response = artifact.ToJsonString();
        FixtureProvider incumbent = new(modelDrifts ? plan.Incumbent with { ModelId = "unexpected-model" } : plan.Incumbent, response, 40);
        FixtureProvider challenger = new(plan.Challenger, response, 35);

        string floors = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Regression", "prompt_regression_baseline.json");
        ModelTierRefreshReport report = await ModelTierRefreshReport.RunAsync(plan, cohort, await File.ReadAllBytesAsync(floors),
            "fixture-plan", "fixture-cohort", incumbent, challenger, "synthetic-fixture", CancellationToken.None);

        PromptAbReport.Pair pair = Assert.Single(Assert.Single(report.Agents).Cases);
        if (modelDrifts)
        {
            Assert.Equal(1, report.LogicalCalls);
            Assert.Single(incumbent.Prompts);
            Assert.Empty(challenger.Prompts);
            Assert.Equal("provider-model-pin-unverified", pair.Baseline.Error);
            Assert.Equal("insufficient-evidence", report.Recommendation);
            return;
        }

        Assert.True(report.LogicalCalls == 2, $"Expected two calls, saw {report.LogicalCalls}. Incumbent: {pair.Baseline}. Challenger: {pair.Candidate}.");
        Assert.Equal(Assert.Single(incumbent.Prompts), Assert.Single(challenger.Prompts));
        Assert.Null(pair.Baseline.Error);
        Assert.Null(pair.Candidate.Error);
        Assert.NotEqual("incomparable", pair.Status);
        Assert.Equal(pair.Baseline.SentSystemSha256, pair.Candidate.SentSystemSha256);
        Assert.Equal(plan.Incumbent.ModelId, pair.Baseline.Usage?.ModelId);
        Assert.Equal(plan.Challenger.ModelId, pair.Candidate.Usage?.ModelId);
        Assert.Equal<double?>(35, pair.Candidate.Usage?.LatencyMs);
        Assert.Equal<decimal?>(0.0004m, pair.Baseline.EstimatedUsd);
        Assert.Equal<decimal?>(0.0002m, pair.Candidate.EstimatedUsd);
        Assert.Equal("ArchLucid:AgentModelTiers:EconomyDeploymentName", report.ConfigurationKey);
        Assert.NotEqual("candidate-for-owner-review", report.Recommendation);
        Assert.False(report.PromotionAuthorized);
        Assert.False(JsonSerializer.SerializeToElement(report, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .GetProperty("promotionAuthorized").GetBoolean());
    }

    [Fact]
    public async Task A_changed_system_prompt_never_reaches_the_second_model()
    {
        FixtureProvider provider = new(Plan().Challenger, "{}", 35);
        PromptAbCompletion.Budget budget = new();
        PromptAbCompletion arm = new(provider, budget, PromptAbHashes.Text("same-user"), PromptAbHashes.Text("locked-system"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => arm.CompleteJsonAsync("changed-system", "same-user"));
        Assert.Empty(provider.Prompts);
        Assert.Equal(0, budget.Calls);
    }

    [Theory]
    [InlineData("comparable-no-regression", 80, "candidate-for-owner-review")]
    [InlineData("comparable-no-regression", 130, "retain-incumbent")]
    [InlineData("comparable-no-regression", null, "insufficient-evidence")]
    [InlineData("critical-regression", 80, "retain-incumbent")]
    [InlineData("incomparable", 80, "insufficient-evidence")]
    public void Advisory_decision_requires_complete_quality_and_cost_latency_evidence(
        string caseStatus, int? challengerMs, string expected)
    {
        ModelTierRefreshPlan plan = Plan();
        PromptAbReport.Arm baseline = new("frozen", "t", "1", "hash", "system", "user",
            new(plan.Incumbent.Deployment, plan.Incumbent.ModelId, 100, 50, 100), 1m, new(1, 1, true), "r0", [], null);
        PromptAbReport.Arm candidate = baseline with
        {
            Usage = new(plan.Challenger.Deployment, plan.Challenger.ModelId, 100, 50, challengerMs),
            EstimatedUsd = 0.6m,
        };
        PromptAbReport.Pair[] pairs = Enumerable.Range(1, 3).Select(i =>
            new PromptAbReport.Pair("gc-00" + i, ["baseline", "candidate"], ["independent-critical"],
                baseline, candidate, i == 3 ? caseStatus : "comparable-no-regression", [])).ToArray();
        PromptAbPlan.Experiment experiment = new(AgentType.Topology, "frozen", "frozen", "prompt", []);
        PromptAbReport.ExperimentReport result = PromptAbReport.Summarize(experiment, pairs);

        ModelTierRefreshReport report = ModelTierRefreshReport.Build(plan, new(6, 400, [result]),
            "p", "c", "f", "synthetic-fixture");
        Assert.Equal(expected, report.Recommendation);
        Assert.False(report.PromotionAuthorized);
    }

    [Fact]
    public void A_refresh_must_name_a_tier_and_two_distinct_models()
    {
        ModelTierRefreshPlan plan = Plan();
        Assert.Throws<InvalidOperationException>(() => (plan with { Tier = null }).ValidatePinsAndPolicy());
        Assert.Throws<InvalidOperationException>(() =>
            (plan with { Challenger = plan.Challenger with { ModelId = plan.Incumbent.ModelId } }).ValidatePinsAndPolicy());
    }

    [Fact]
    public void The_live_plan_reads_named_tier_agent_and_benefit()
    {
        string path = Path.GetTempFileName();
        try
        {
            JsonSerializerOptions options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
            ModelTierRefreshPlan expected = Plan() with { Tier = LlmModelTier.Standard };
            File.WriteAllText(path, JsonSerializer.Serialize(expected, options));

            var (actual, digest) = ModelTierRefreshPlan.Read(path);
            Assert.Equal(expected.Tier, actual.Tier);
            Assert.Equal(expected.Policy, actual.Policy);
            Assert.Equal(expected.Incumbent, actual.Incumbent);
            Assert.Equal(AgentType.Topology, Assert.Single(actual.Agents).Agent);
            Assert.Equal(64, digest.Length);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static ModelTierRefreshPlan Plan() => new(
        1, LlmModelTier.Economy, new("old-deployment", "old-model", 2, 4), new("new-deployment", "new-model", 1, 2),
        new(ModelTierRefreshPlan.Benefit.Cost, 0.1m, 1m, 1.1m),
        [new(AgentType.Topology, "frozen", [new("gc-001")])]);

    private sealed class FixtureProvider(
        ModelTierRefreshPlan.DeploymentPin pin, string response, double latencyMs) : IAgentCompletionClient
    {
        public LlmProviderDescriptor Descriptor =>
            LlmProviderDescriptor.ForAzureOpenAi(new Uri("https://fixture.invalid"), pin.Deployment);

        internal List<(string System, string User)> Prompts { get; } = [];

        public Task<string> CompleteJsonAsync(string systemPrompt, string userPrompt, int? maxTokens = null,
            float? temperature = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Prompts.Add((systemPrompt, userPrompt));
            using Activity? span = ArchLucidInstrumentation.AgentLlmCompletion.StartActivity("gen_ai.chat.completion");
            span?.SetTag("gen_ai.request.model", pin.Deployment);
            span?.SetTag("gen_ai.response.model", pin.ModelId);
            span?.SetTag("gen_ai.usage.input_tokens", 100);
            span?.SetTag("gen_ai.usage.output_tokens", 50);
            span?.SetTag("gen_ai.completion.latency_ms", latencyMs);
            return Task.FromResult(response);
        }
    }
}
