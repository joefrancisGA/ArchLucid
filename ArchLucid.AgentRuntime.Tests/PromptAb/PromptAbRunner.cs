using System.Text.Json;

using ArchLucid.AgentRuntime.Prompts;
using ArchLucid.AgentRuntime.Tests.DriftDetection;
using ArchLucid.AgentRuntime.Tests.Support;
using ArchLucid.Contracts.Abstractions.Agents;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.GoldenCorpus;
using ArchLucid.Core.Scoping;

using Moq;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

internal static class PromptAbRunner
{
    internal static async Task<PromptAbReport> RunAsync(
        PromptAbPlan plan, GoldenCohortDocument cohort, byte[] floorsBytes, string planSha, string cohortSha,
        IAgentCompletionClient provider, string mode, CancellationToken cancellationToken)
    {
        plan.Validate(cohort);
        using JsonDocument floors = JsonDocument.Parse(floorsBytes);
        IAgentSystemPromptCatalog catalog = AgentPromptCatalogTestFactory.Create();
        var experiments = new List<(PromptAbPlan.Experiment Experiment, ResolvedSystemPrompt Baseline, ResolvedSystemPrompt Candidate)>();
        foreach (PromptAbPlan.Experiment experiment in plan.Experiments)
        {
            ResolvedSystemPrompt standard = await catalog.ResolveAsync(experiment.Agent, cancellationToken: cancellationToken);
            ResolvedSystemPrompt baseline = Resolve(standard, experiment.BaselineKey, experiment.BaselinePrompt ?? standard.Text);
            ResolvedSystemPrompt candidate = Resolve(standard, experiment.CandidateKey, experiment.CandidatePrompt);
            if (baseline.ContentSha256Hex == candidate.ContentSha256Hex)
                throw new InvalidOperationException("Baseline and candidate must have different prompt content.");
            ValidateFloor(floors.RootElement, "minStructuralCompletenessByAgentType", experiment.Agent);
            ValidateFloor(floors.RootElement, "minSemanticScoreByAgentType", experiment.Agent);
            experiments.Add((experiment, baseline, candidate));
        }

        Mock<IScopeContextProvider> scope = new();
        scope.Setup(x => x.GetCurrentScope()).Returns(new ScopeContext
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        });

        PromptAbCompletion.Budget budget = new();
        List<PromptAbReport.ExperimentReport> reports = [];
        foreach (var (experiment, baselinePrompt, candidatePrompt) in experiments)
        {
            List<PromptAbReport.Pair> pairs = [];
            foreach (PromptAbPlan.Case testCase in experiment.Cases)
            {
                GoldenCohortItem item = cohort.Items.Single(i => i.Id == testCase.Id);
                bool candidateFirst = pairs.Count % 2 == 1;
                ResolvedSystemPrompt firstPrompt = candidateFirst ? candidatePrompt : baselinePrompt;
                ResolvedSystemPrompt secondPrompt = candidateFirst ? baselinePrompt : candidatePrompt;
                PromptAbReport.Arm first = await RunArmAsync(plan, experiment.Agent, item, testCase, firstPrompt,
                    new PromptAbCompletion(provider, budget), scope.Object, floors.RootElement, cancellationToken);
                if (first.Error == "provider-model-pin-unverified")
                    budget.ModelPinFailed = true;
                // Only make the second call when its first-arm input is available and its model pin remains trustworthy.
                PromptAbReport.Arm second = first.UserInputSha256 is null || budget.ModelPinFailed
                    ? MakeError(secondPrompt, "first-arm-input-or-model-unavailable")
                    : await RunArmAsync(plan, experiment.Agent, item, testCase, secondPrompt,
                        new PromptAbCompletion(provider, budget, first.UserInputSha256), scope.Object,
                        floors.RootElement, cancellationToken);
                if (second.Error == "provider-model-pin-unverified")
                    budget.ModelPinFailed = true;
                pairs.Add(PromptAbReport.Compare(testCase, candidateFirst,
                    candidateFirst ? second : first, candidateFirst ? first : second, plan.ModelId));
            }
            reports.Add(PromptAbReport.Summarize(experiment, pairs.ToArray()));
        }

        return new PromptAbReport(1, mode, planSha, cohortSha, PromptAbHashes.Bytes(floorsBytes), plan.Deployment,
            plan.ModelId, budget.Calls, budget.InputBytes, PromptAbCompletion.OutputTokenLimit,
            plan.InputUsdPerMillion, plan.OutputUsdPerMillion, reports.ToArray());
    }

    private static void ValidateFloor(JsonElement floors, string field, AgentType agent)
    {
        double value = floors.GetProperty(field).GetProperty(agent.ToString()).GetDouble();
        if (!double.IsFinite(value) || value is <= 0 or > 1)
            throw new InvalidOperationException("The canonical prompt evaluation floor must lie in (0, 1].");
    }

    private static async Task<PromptAbReport.Arm> RunArmAsync(
        PromptAbPlan plan, AgentType agent, GoldenCohortItem item, PromptAbPlan.Case testCase, ResolvedSystemPrompt prompt,
        PromptAbCompletion completion, IScopeContextProvider scope, JsonElement floors, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(45));
            ArchitectureRequest request = GoldenCohortArchitectureRequestFactory.FromCohortItem(item);
            string runId = PromptAbHashes.StableRunId(item.Id);
            AgentTask task = GoldenCohortDriftScenarioFixtures.BuildStandardQuad(runId).Single(t => t.AgentType == agent);
            AgentEvidencePackage evidence = GoldenCohortDriftScenarioFixtures.BuildEvidence(runId, request);
            CapturingAgentExecutionTraceRecorder trace = new();
            IAgentHandler handler = GoldenCohortLiveAoaiExecutorFactory.CreateHandlers(
                    completion, new PinnedCatalog(agent, prompt), trace, scope, usePromptDrivenCost: true)
                .Single(h => h.AgentType == agent);
            AgentResult result = await handler.ExecuteAsync(runId, request, evidence, task, deadline.Token);

            if (completion.Observed?.Deployment != plan.Deployment || completion.Observed?.ModelId != plan.ModelId)
                return MakeError(prompt, "provider-model-pin-unverified", completion, plan);
            if (result.PromptVariantKey != prompt.PromptVariantKey || trace.CallCount != 1
                || trace.LastCall is not { ParseSucceeded: true, IsSimulatorExecution: false } call
                || call.PromptRepro?.SystemPromptContentSha256Hex != prompt.ContentSha256Hex
                || completion.UserSha is null)
                return MakeError(prompt, "missing-variant-execution-trace", completion, plan);

            var (score, resultSha, missing) = PromptAbReport.Evaluate(result, agent, testCase.CriticalExpectations ?? [], floors);
            return new PromptAbReport.Arm(prompt.PromptVariantKey!, prompt.TemplateId, prompt.TemplateVersion,
                prompt.ContentSha256Hex, completion.SystemSha, completion.UserSha, completion.Observed,
                PromptAbReport.EstimateUsd(plan, completion.Observed), score, resultSha, missing, null);
        }
        catch (OperationCanceledException)
        {
            return MakeError(prompt, "deadline-or-cancellation", completion, plan);
        }
        catch (Exception ex)
        {
            // Error type only. Provider errors can contain deployment details or prompt fragments.
            string reason = completion.Observed is { } observed
                            && (observed.Deployment != plan.Deployment || observed.ModelId != plan.ModelId)
                ? "provider-model-pin-unverified"
                : ex.GetType().Name;
            return MakeError(prompt, reason, completion, plan);
        }
    }

    private static ResolvedSystemPrompt Resolve(ResolvedSystemPrompt baseline, string key, string text) =>
        baseline with { Text = text, PromptVariantKey = key, ContentSha256Hex = AgentPromptCanonicalHasher.Sha256HexUtf8Normalized(text) };

    private static PromptAbReport.Arm MakeError(ResolvedSystemPrompt prompt, string reason, PromptAbCompletion? completion = null,
        PromptAbPlan? plan = null) =>
        new(prompt.PromptVariantKey!, prompt.TemplateId, prompt.TemplateVersion, prompt.ContentSha256Hex,
            completion?.SystemSha, completion?.UserSha, completion?.Observed,
            plan is null ? null : PromptAbReport.EstimateUsd(plan, completion?.Observed), null, null, [], reason);

    private sealed class PinnedCatalog(AgentType agent, ResolvedSystemPrompt prompt) : IAgentSystemPromptCatalog
    {
        public Task<ResolvedSystemPrompt> ResolveAsync(AgentType agentType, Guid? tenantId = null, Guid? runId = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return agentType == agent ? Task.FromResult(prompt)
                : throw new InvalidOperationException("A prompt A/B arm cannot resolve a different agent.");
        }
    }
}
