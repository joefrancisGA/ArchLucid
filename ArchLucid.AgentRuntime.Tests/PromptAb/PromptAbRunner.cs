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
    internal enum Treatment { Prompt, Model }

    internal sealed record Target(
        string Deployment, string ModelId, decimal? InputUsdPerMillion, decimal? OutputUsdPerMillion,
        IAgentCompletionClient Provider);

    internal sealed record ComparisonResult(
        int LogicalCalls, int InputBytes, PromptAbReport.ExperimentReport[] Experiments);

    internal static async Task<PromptAbReport> RunAsync(
        PromptAbPlan plan, GoldenCohortDocument cohort, byte[] floorsBytes, string planSha, string cohortSha,
        IAgentCompletionClient provider, string mode, CancellationToken cancellationToken)
    {
        plan.Validate(cohort);
        Target target = new(plan.Deployment, plan.ModelId, plan.InputUsdPerMillion, plan.OutputUsdPerMillion, provider);
        ComparisonResult comparison = await RunComparisonsAsync(plan.Experiments, cohort, floorsBytes, target, target,
            Treatment.Prompt, cancellationToken);
        return new PromptAbReport(1, mode, planSha, cohortSha, PromptAbHashes.Bytes(floorsBytes), plan.Deployment,
            plan.ModelId, comparison.LogicalCalls, comparison.InputBytes, PromptAbCompletion.OutputTokenLimit,
            plan.InputUsdPerMillion, plan.OutputUsdPerMillion, comparison.Experiments);
    }

    internal static async Task<ComparisonResult> RunComparisonsAsync(
        IReadOnlyList<PromptAbPlan.Experiment> planExperiments, GoldenCohortDocument cohort, byte[] floorsBytes,
        Target incumbent, Target challenger, Treatment treatment, CancellationToken cancellationToken)
    {
        bool compareModels = treatment == Treatment.Model;
        bool sameTarget = incumbent.Deployment == challenger.Deployment && incumbent.ModelId == challenger.ModelId;
        if ((!compareModels && (!sameTarget || !ReferenceEquals(incumbent.Provider, challenger.Provider)))
            || (compareModels && (incumbent.Deployment == challenger.Deployment || incumbent.ModelId == challenger.ModelId)))
            throw new InvalidOperationException("Vary exactly one treatment: the prompt, or the pinned model deployment.");

        using JsonDocument floors = JsonDocument.Parse(floorsBytes);
        IAgentSystemPromptCatalog catalog = AgentPromptCatalogTestFactory.Create();
        var experiments = new List<(PromptAbPlan.Experiment Experiment, ResolvedSystemPrompt Baseline, ResolvedSystemPrompt Candidate)>();
        foreach (PromptAbPlan.Experiment experiment in planExperiments)
        {
            ResolvedSystemPrompt standard = await catalog.ResolveAsync(experiment.Agent, cancellationToken: cancellationToken);
            ResolvedSystemPrompt baseline = Resolve(standard, experiment.BaselineKey, experiment.BaselinePrompt ?? standard.Text);
            ResolvedSystemPrompt candidate = Resolve(standard, experiment.CandidateKey, experiment.CandidatePrompt);
            bool samePrompt = string.Equals(baseline.Text, candidate.Text, StringComparison.Ordinal);
            if (compareModels ? !samePrompt || baseline.PromptVariantKey != candidate.PromptVariantKey
                              : baseline.ContentSha256Hex == candidate.ContentSha256Hex)
                throw new InvalidOperationException("Model comparisons require one fixed prompt. Prompt comparisons require different prompts.");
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
                Target firstTarget = candidateFirst ? challenger : incumbent;
                Target secondTarget = candidateFirst ? incumbent : challenger;
                PromptAbReport.Arm first = await RunArmAsync(firstTarget, experiment.Agent, item, testCase, firstPrompt,
                    new PromptAbCompletion(firstTarget.Provider, budget), scope.Object, floors.RootElement, cancellationToken);
                if (first.Error == "provider-model-pin-unverified")
                    budget.ModelPinFailed = true;
                // Only make the second call when its first-arm input is available and its model pin remains trustworthy.
                PromptAbReport.Arm second = first.UserInputSha256 is null || first.SentSystemSha256 is null || budget.ModelPinFailed
                    ? MakeError(secondPrompt, "first-arm-input-or-model-unavailable")
                    : await RunArmAsync(secondTarget, experiment.Agent, item, testCase, secondPrompt,
                        new PromptAbCompletion(secondTarget.Provider, budget, first.UserInputSha256,
                            compareModels ? first.SentSystemSha256 : null), scope.Object,
                        floors.RootElement, cancellationToken);
                if (second.Error == "provider-model-pin-unverified")
                    budget.ModelPinFailed = true;
                PromptAbReport.Arm baselineArm = candidateFirst ? second : first;
                PromptAbReport.Arm candidateArm = candidateFirst ? first : second;
                pairs.Add(compareModels
                    ? PromptAbReport.CompareModels(testCase, candidateFirst, baselineArm, candidateArm, incumbent, challenger)
                    : PromptAbReport.Compare(testCase, candidateFirst, baselineArm, candidateArm, incumbent.ModelId));
            }
            reports.Add(PromptAbReport.Summarize(experiment, pairs.ToArray()));
        }

        return new ComparisonResult(budget.Calls, budget.InputBytes, reports.ToArray());
    }

    private static void ValidateFloor(JsonElement floors, string field, AgentType agent)
    {
        double value = floors.GetProperty(field).GetProperty(agent.ToString()).GetDouble();
        if (!double.IsFinite(value) || value is <= 0 or > 1)
            throw new InvalidOperationException("The canonical prompt evaluation floor must lie in (0, 1].");
    }

    private static async Task<PromptAbReport.Arm> RunArmAsync(
        Target target, AgentType agent, GoldenCohortItem item, PromptAbPlan.Case testCase, ResolvedSystemPrompt prompt,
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
            // The renderer includes the package ID. Freeze the synthetic ID across arms and repeat runs.
            evidence.EvidencePackageId = runId;
            evidence.CreatedUtc = DateTime.UnixEpoch;
            CapturingAgentExecutionTraceRecorder trace = new();
            IAgentHandler handler = GoldenCohortLiveAoaiExecutorFactory.CreateHandlers(
                    completion, new PinnedCatalog(agent, prompt), trace, scope, usePromptDrivenCost: true)
                .Single(h => h.AgentType == agent);
            AgentResult result = await handler.ExecuteAsync(runId, request, evidence, task, deadline.Token);

            if (completion.Observed?.Deployment != target.Deployment || completion.Observed?.ModelId != target.ModelId)
                return MakeError(prompt, "provider-model-pin-unverified", completion, target);
            if (result.PromptVariantKey != prompt.PromptVariantKey || trace.CallCount != 1
                || trace.LastCall is not { ParseSucceeded: true, IsSimulatorExecution: false } call
                || call.PromptRepro?.SystemPromptContentSha256Hex != prompt.ContentSha256Hex
                || completion.UserSha is null)
                return MakeError(prompt, "missing-variant-execution-trace", completion, target);

            var (score, resultSha, missing) = PromptAbReport.Evaluate(result, agent, testCase.CriticalExpectations ?? [], floors);
            return new PromptAbReport.Arm(prompt.PromptVariantKey!, prompt.TemplateId, prompt.TemplateVersion,
                prompt.ContentSha256Hex, completion.SystemSha, completion.UserSha, completion.Observed,
                PromptAbReport.EstimateUsd(target, completion.Observed), score, resultSha, missing, null);
        }
        catch (OperationCanceledException)
        {
            return MakeError(prompt, "deadline-or-cancellation", completion, target);
        }
        catch (Exception ex)
        {
            // Error type only. Provider errors can contain deployment details or prompt fragments.
            string reason = completion.Observed is { } observed
                            && (observed.Deployment != target.Deployment || observed.ModelId != target.ModelId)
                ? "provider-model-pin-unverified"
                : ex.GetType().Name;
            return MakeError(prompt, reason, completion, target);
        }
    }

    private static ResolvedSystemPrompt Resolve(ResolvedSystemPrompt baseline, string key, string text) =>
        baseline with { Text = text, PromptVariantKey = key, ContentSha256Hex = AgentPromptCanonicalHasher.Sha256HexUtf8Normalized(text) };

    private static PromptAbReport.Arm MakeError(ResolvedSystemPrompt prompt, string reason, PromptAbCompletion? completion = null,
        Target? target = null) =>
        new(prompt.PromptVariantKey!, prompt.TemplateId, prompt.TemplateVersion, prompt.ContentSha256Hex,
            completion?.SystemSha, completion?.UserSha, completion?.Observed,
            target is null ? null : PromptAbReport.EstimateUsd(target, completion?.Observed), null, null, [], reason);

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
