using ArchLucid.Core.Configuration;
using ArchLucid.Core.GoldenCorpus;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

internal sealed record ModelTierRefreshReport(
    int SchemaVersion, string Mode, string Tier, string ConfigurationKey, string PlanSha256, string CohortSha256,
    string ScoreFloorsSha256, ModelTierRefreshPlan.DeploymentPin Incumbent, ModelTierRefreshPlan.DeploymentPin Challenger,
    ModelTierRefreshPlan.DecisionPolicy Policy, int LogicalCalls, int InputBytes, int OutputTokensPerCallLimit,
    ModelTierRefreshReport.AgentDecision[] Agents, string Recommendation)
{
    public bool PromotionAuthorized => false;

    internal sealed record Measurements(decimal MeanEstimatedUsd, double MeanProviderLatencyMs);
    internal sealed record AgentDecision(
        string Agent, PromptAbReport.Pair[] Cases, PromptAbReport.Aggregate IncumbentQualityAndUsage,
        PromptAbReport.Aggregate ChallengerQualityAndUsage, Measurements? Incumbent, Measurements? Challenger,
        decimal? CostRatio, double? LatencyRatio, string Decision);

    internal static async Task<ModelTierRefreshReport> RunAsync(
        ModelTierRefreshPlan plan, GoldenCohortDocument cohort, byte[] floors, string planDigest, string cohortDigest,
        IAgentCompletionClient incumbent, IAgentCompletionClient challenger, string mode, CancellationToken cancellationToken)
    {
        PromptAbPlan.Experiment[] experiments = await plan.PrepareAsync(cohort, cancellationToken);
        PromptAbRunner.ComparisonResult result = await PromptAbRunner.RunComparisonsAsync(
            experiments, cohort, floors, plan.Incumbent.ToTarget(incumbent), plan.Challenger.ToTarget(challenger),
            PromptAbRunner.Treatment.Model, cancellationToken);
        return Build(plan, result, planDigest, cohortDigest, PromptAbHashes.Bytes(floors), mode);
    }

    internal static ModelTierRefreshReport Build(
        ModelTierRefreshPlan plan, PromptAbRunner.ComparisonResult comparison, string planDigest, string cohortDigest,
        string floorsDigest, string mode)
    {
        AgentDecision[] decisions = comparison.Experiments.Select(e => Decide(plan.Policy, e)).ToArray();
        string recommendation = decisions.Any(a => a.Decision == "retain-incumbent")
            ? "retain-incumbent"
            : decisions.Length == 0 || decisions.Any(a => a.Decision == "insufficient-evidence")
                ? "insufficient-evidence"
                : decisions.Any(a => a.Decision == "benefit-observed")
                    ? "candidate-for-owner-review"
                    : "no-demonstrated-benefit";
        return new ModelTierRefreshReport(1, mode, plan.Tier!.Value.ToString(),
            $"{AgentModelTierOptions.SectionPath}:{plan.Tier}DeploymentName", planDigest, cohortDigest, floorsDigest,
            plan.Incumbent, plan.Challenger, plan.Policy, comparison.LogicalCalls, comparison.InputBytes,
            PromptAbCompletion.OutputTokenLimit, decisions, recommendation);
    }

    private static AgentDecision Decide(ModelTierRefreshPlan.DecisionPolicy policy, PromptAbReport.ExperimentReport result)
    {
        PromptAbReport.Pair[] paired = result.Cases.Where(p => p.Status != "incomparable").ToArray();
        Measurements? incumbent = Measure(paired.Select(p => p.Baseline).ToArray());
        Measurements? challenger = Measure(paired.Select(p => p.Candidate).ToArray());
        decimal? costRatio = incumbent is { MeanEstimatedUsd: > 0 } && challenger is not null
            ? challenger.MeanEstimatedUsd / incumbent.MeanEstimatedUsd : null;
        double? latencyRatio = incumbent is { MeanProviderLatencyMs: > 0 } && challenger is not null
            ? challenger.MeanProviderLatencyMs / incumbent.MeanProviderLatencyMs : null;

        string decision;
        if (paired.Any(p => p.Status != "comparable-no-regression"))
            decision = "retain-incumbent";
        else if (paired.Length < 3 || paired.Length != result.Cases.Length
                 || paired.All(p => p.CriticalExpectationIds.Length == 0) || costRatio is null || latencyRatio is null)
            decision = "insufficient-evidence";
        else if (costRatio > policy.MaximumCostRatio || latencyRatio > (double)policy.MaximumLatencyRatio)
            decision = "retain-incumbent";
        else
        {
            bool enough = policy.PrimaryBenefit switch
            {
                ModelTierRefreshPlan.Benefit.Cost => 1m - costRatio.Value >= policy.MinimumBenefit,
                ModelTierRefreshPlan.Benefit.Latency => 1d - latencyRatio.Value >= (double)policy.MinimumBenefit,
                ModelTierRefreshPlan.Benefit.Quality =>
                    result.Candidate.MeanStructural - result.Baseline.MeanStructural >= (double)policy.MinimumBenefit
                    || result.Candidate.MeanSemantic - result.Baseline.MeanSemantic >= (double)policy.MinimumBenefit,
                _ => false,
            };
            decision = enough ? "benefit-observed" : "no-demonstrated-benefit";
        }

        return new AgentDecision(result.Agent, result.Cases, result.Baseline, result.Candidate,
            incumbent, challenger, costRatio, latencyRatio, decision);
    }

    private static Measurements? Measure(PromptAbReport.Arm[] arms)
    {
        if (arms.Length == 0 || arms.Any(arm => arm.EstimatedUsd is null or <= 0
                || arm.Usage?.LatencyMs is not double ms || ms <= 0 || !double.IsFinite(ms)))
            return null;
        return new Measurements(arms.Average(a => a.EstimatedUsd!.Value), arms.Average(a => a.Usage!.LatencyMs!.Value));
    }
}
