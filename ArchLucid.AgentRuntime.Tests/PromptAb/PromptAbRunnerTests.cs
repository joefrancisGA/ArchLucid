using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.GoldenCorpus;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class PromptAbRunnerTests
{
    private const string Deployment = "fixture-deployment";
    private const string Model = "fixture-model";

    [Theory]
    [InlineData(AgentType.Topology, "golden-agent-result-valid.json", "task-topology")]
    [InlineData(AgentType.Cost, "golden-agent-result-cost.json", "task-cost")]
    [InlineData(AgentType.Compliance, "golden-agent-result-compliance.json", "task-compliance")]
    [InlineData(AgentType.Critic, "golden-agent-result-critic.json", "task-critic")]
    public async Task Real_handlers_run_both_distinct_prompts_against_identical_synthetic_inputs(
        AgentType agent, string fixture, string taskId)
    {
        GoldenCohortItem item = new() { Id = "gc-001", Title = "Synthetic architecture" };
        GoldenCohortDocument cohort = new() { Items = [item] };
        string runId = PromptAbHashes.StableRunId(item.Id);
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "GoldenAgentResults", fixture);
        JsonNode response = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
        response["runId"] = runId;
        response["taskId"] = taskId;
        string floorsPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Regression", "prompt_regression_baseline.json");

        SyntheticProvider provider = new(response.ToJsonString());
        PromptAbPlan plan = new(1, Deployment, Model,
            [new(agent, "control", "new", "Candidate system prompt.", [new(item.Id)], "Baseline system prompt.")],
            InputUsdPerMillion: 1, OutputUsdPerMillion: 2);

        PromptAbReport report = await PromptAbRunner.RunAsync(plan, cohort, await File.ReadAllBytesAsync(floorsPath),
            "fixture-plan", "fixture-cohort", provider, "synthetic-fixture", CancellationToken.None);
        PromptAbReport.ExperimentReport experiment = Assert.Single(report.Experiments);
        PromptAbReport.Pair pair = Assert.Single(experiment.Cases);
        Assert.True(report.LogicalCalls == 2, $"Expected two calls, saw {report.LogicalCalls}. Baseline: {pair.Baseline}. Candidate: {pair.Candidate}.");
        Assert.Equal(2, provider.Messages.Count);
        Assert.NotEqual(provider.Messages[0].System, provider.Messages[1].System);
        Assert.Equal(provider.Messages[0].User, provider.Messages[1].User);
        Assert.Equal("control", pair.Baseline.Variant);
        Assert.Equal("new", pair.Candidate.Variant);
        Assert.Null(pair.Baseline.Error);
        Assert.Null(pair.Candidate.Error);
        Assert.NotNull(pair.Baseline.Quality);
        Assert.NotNull(pair.Candidate.Quality);
        Assert.Equal(pair.Baseline.UserInputSha256, pair.Candidate.UserInputSha256);
        Assert.NotEqual(pair.Baseline.SentSystemSha256, pair.Candidate.SentSystemSha256);
        Assert.Equal<int?>(200, pair.Candidate.Usage?.InputTokens);
        Assert.Equal<decimal?>(0.0004m, pair.Candidate.EstimatedUsd);
        Assert.NotEqual("candidate-for-owner-review", experiment.Recommendation);
    }

    [Fact]
    public async Task Changed_user_input_or_a_second_attempt_never_reaches_the_provider()
    {
        SyntheticProvider provider = new("{}");
        PromptAbCompletion.Budget budget = new();
        PromptAbCompletion arm = new(provider, budget, PromptAbHashes.Text("approved"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => arm.CompleteJsonAsync("a", "changed"));
        Assert.Empty(provider.Messages);
        _ = await arm.CompleteJsonAsync("a", "approved");
        await Assert.ThrowsAsync<InvalidOperationException>(() => arm.CompleteJsonAsync("a", "approved"));
        Assert.Single(provider.Messages);
        Assert.Equal(1, budget.Calls);
    }

    [Fact]
    public void A_lost_critical_expectation_blocks_recommendation_despite_better_mean_scores()
    {
        PromptAbPlan.Case testCase = new("gc-001", [new("must-find", "Compliance", "required control", "evidence:fixed")]);
        PromptAbPlan.Experiment experiment = new(AgentType.Compliance, "b", "c", "candidate", [testCase]);
        PromptAbReport.Arm baseline = new("b", "template", "1", "b-hash", "sent-b", "same-input",
            new(Deployment, Model, 200, 100), 1m, new(0.95, 0.85, true), "result-b", [], null);
        PromptAbReport.Arm candidate = baseline with
        {
            Variant = "c", SentSystemSha256 = "sent-c", MissingCritical = ["must-find"],
            Quality = new(1, 1, true), EstimatedUsd = 0.5m,
        };
        PromptAbReport.Pair pair = PromptAbReport.Compare(testCase, false, baseline, candidate, Model);
        Assert.Equal("critical-regression", pair.Status);
        Assert.Equal("must-find", Assert.Single(pair.LostCritical));
        Assert.Equal("retain-baseline", PromptAbReport.Summarize(experiment, [pair]).Recommendation);

        PromptAbReport.Pair wrongModel = PromptAbReport.Compare(testCase, false, baseline,
            candidate with { Usage = new(Deployment, "different-model", 100, 50) }, Model);
        Assert.Equal("incomparable", wrongModel.Status);
    }

    [Fact]
    public void A_matching_message_without_the_expected_anchor_or_severity_does_not_satisfy_the_oracle()
    {
        string floorsPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Regression", "prompt_regression_baseline.json");
        using JsonDocument floors = JsonDocument.Parse(File.ReadAllText(floorsPath));
        AgentResult result = new() { AgentType = AgentType.Compliance, TaskId = "fixture-task" };
        ArchitectureFinding finding = new()
        {
            SourceAgent = AgentType.Compliance,
            Category = "Compliance",
            Message = "Missing required control.",
            Severity = FindingSeverity.Error,
            EvidenceRefs = ["unrelated"],
        };
        result.Findings.Add(finding);
        PromptAbPlan.CriticalExpectation[] expectations = [new("known", "Compliance", "required control", "evidence:fixed")];
        Assert.Equal("known", Assert.Single(PromptAbReport.Evaluate(result, AgentType.Compliance, expectations, floors.RootElement).Missing));

        finding.Severity = FindingSeverity.Critical;
        Assert.Equal("known", Assert.Single(PromptAbReport.Evaluate(result, AgentType.Compliance, expectations, floors.RootElement).Missing));

        finding.EvidenceRefs = ["evidence:fixed"];
        Assert.Empty(PromptAbReport.Evaluate(result, AgentType.Compliance, expectations, floors.RootElement).Missing);
    }

    [Fact]
    public void The_plan_rejects_duplicate_or_non_corpus_cases()
    {
        GoldenCohortDocument cohort = new() { Items = [new GoldenCohortItem { Id = "gc-001" }] };
        PromptAbPlan duplicate = new(1, Deployment, Model,
            [new(AgentType.Critic, "b", "c", "candidate", [new("gc-001"), new("gc-001")])]);
        Assert.Throws<InvalidOperationException>(() => duplicate.Validate(cohort));

        PromptAbPlan unapproved = duplicate with
        {
            Experiments = [duplicate.Experiments[0] with { Cases = [new("customer-workspace")] }],
        };
        Assert.Throws<InvalidOperationException>(() => unapproved.Validate(cohort));
    }

    private sealed class SyntheticProvider(string result) : IAgentCompletionClient
    {
        public LlmProviderDescriptor Descriptor =>
            LlmProviderDescriptor.ForAzureOpenAi(new Uri("https://fixture.invalid"), Deployment);

        internal List<(string System, string User)> Messages { get; } = [];

        public Task<string> CompleteJsonAsync(string systemPrompt, string userPrompt, int? maxTokens = null,
            float? temperature = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Assert.Equal<int?>(PromptAbCompletion.OutputTokenLimit, maxTokens);
            Assert.Null(temperature);
            Messages.Add((systemPrompt, userPrompt));
            using Activity? span = ArchLucidInstrumentation.AgentLlmCompletion.StartActivity("gen_ai.chat.completion");
            span?.SetTag("gen_ai.request.model", Deployment);
            span?.SetTag("gen_ai.response.model", Model);
            span?.SetTag("gen_ai.usage.input_tokens", 200);
            span?.SetTag("gen_ai.usage.output_tokens", 100);
            return Task.FromResult(result);
        }
    }
}
