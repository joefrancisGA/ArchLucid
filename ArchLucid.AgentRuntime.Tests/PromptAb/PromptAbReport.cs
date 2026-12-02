using System.Text.Json;

using ArchLucid.AgentRuntime.Evaluation;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.AgentEvaluation;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

internal sealed record PromptAbReport(
    int SchemaVersion, string Mode, string PlanSha256, string CohortSha256, string ScoreFloorsSha256,
    string Deployment, string ExpectedModelId, int LogicalCalls, int InputBytes, int OutputTokensPerCallLimit,
    decimal? InputUsdPerMillion, decimal? OutputUsdPerMillion,
    PromptAbReport.ExperimentReport[] Experiments)
{
    internal sealed record Score(double Structural, double Semantic, bool MeetsFloor);
    internal sealed record Arm(
        string Variant, string TemplateId, string TemplateVersion, string VariantSha256,
        string? SentSystemSha256, string? UserInputSha256, PromptAbCompletion.Usage? Usage,
        decimal? EstimatedUsd, Score? Quality, string? ResultSha256, string[] MissingCritical, string? Error);

    internal sealed record Pair(string CaseId, string[] PlannedOrder, string[] CriticalExpectationIds, Arm Baseline,
        Arm Candidate, string Status, string[] LostCritical);

    internal sealed record Aggregate(int ScoredCases, double? MeanStructural, double? MeanSemantic,
        int TokenUsageCases, int? InputTokens, int? OutputTokens, decimal? EstimatedUsd);

    internal sealed record ExperimentReport(string Agent, string BaselineVariant, string CandidateVariant,
        Pair[] Cases, Aggregate Baseline, Aggregate Candidate, string Recommendation);

    internal static (Score Score, string ResultSha, string[] Missing) Evaluate(
        AgentResult result, AgentType agent, PromptAbPlan.CriticalExpectation[] expectations, JsonElement floors)
    {
        string json = JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        AgentOutputEvaluationScore structural = new AgentOutputEvaluator().Evaluate(result.TaskId, json, agent);
        AgentOutputSemanticScore semantic = new HeuristicAgentOutputSemanticEvaluator().Evaluate(result.TaskId, json, agent);
        double structuralMin = floors.GetProperty("minStructuralCompletenessByAgentType")
            .GetProperty(agent.ToString()).GetDouble();
        double semanticMin = floors.GetProperty("minSemanticScoreByAgentType").GetProperty(agent.ToString()).GetDouble();

        string[] missing = expectations.Where(expected => !result.Findings.Any(finding =>
                finding.SeverityStored && finding.Severity == FindingSeverity.Critical
                && string.Equals(finding.Category, expected.Category, StringComparison.OrdinalIgnoreCase)
                && finding.Message.Contains(expected.MessageContains, StringComparison.OrdinalIgnoreCase)
                && finding.EvidenceRefs.Contains(expected.EvidenceRef, StringComparer.Ordinal)))
            .Select(expected => expected.Id).Order(StringComparer.Ordinal).ToArray();

        return (new Score(structural.StructuralCompletenessRatio, semantic.OverallSemanticScore,
            !structural.IsJsonParseFailure && structural.StructuralCompletenessRatio >= structuralMin
            && semantic.OverallSemanticScore >= semanticMin), PromptAbHashes.Text(json), missing);
    }

    internal static Pair Compare(PromptAbPlan.Case testCase, bool candidateFirst, Arm baseline, Arm candidate, string modelId) =>
        CompareMatchedInputs(testCase, candidateFirst, baseline, candidate,
            baseline.SentSystemSha256 != candidate.SentSystemSha256
            && baseline.Usage is { Deployment: not null } usage
            && usage.Deployment == candidate.Usage?.Deployment
            && usage.ModelId == modelId && candidate.Usage?.ModelId == modelId);

    internal static Pair CompareModels(
        PromptAbPlan.Case testCase, bool candidateFirst, Arm baseline, Arm candidate,
        PromptAbRunner.Target incumbent, PromptAbRunner.Target challenger) =>
        CompareMatchedInputs(testCase, candidateFirst, baseline, candidate,
            incumbent.Deployment != challenger.Deployment && incumbent.ModelId != challenger.ModelId
            && baseline.VariantSha256 == candidate.VariantSha256
            && baseline.SentSystemSha256 == candidate.SentSystemSha256
            && baseline.Usage?.Deployment == incumbent.Deployment && baseline.Usage?.ModelId == incumbent.ModelId
            && candidate.Usage?.Deployment == challenger.Deployment && candidate.Usage?.ModelId == challenger.ModelId);

    private static Pair CompareMatchedInputs(
        PromptAbPlan.Case testCase, bool candidateFirst, Arm baseline, Arm candidate, bool treatmentMatches)
    {
        string[] lost = candidate.MissingCritical.Except(baseline.MissingCritical, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal).ToArray();
        string status;
        if (baseline.Error is not null || candidate.Error is not null || baseline.Quality is null || candidate.Quality is null
            || baseline.UserInputSha256 is null || baseline.UserInputSha256 != candidate.UserInputSha256
            || baseline.SentSystemSha256 is null || candidate.SentSystemSha256 is null
            || !treatmentMatches)
            status = "incomparable";
        else if (lost.Length > 0)
            status = "critical-regression";
        else if (candidate.MissingCritical.Length > 0)
            status = "candidate-missed-critical";
        else if (!candidate.Quality.MeetsFloor)
            status = "candidate-below-floor";
        else if (candidate.Quality.Structural < baseline.Quality.Structural || candidate.Quality.Semantic < baseline.Quality.Semantic)
            status = "quality-regression";
        else
            status = "comparable-no-regression";

        return new Pair(testCase.Id, candidateFirst ? ["candidate", "baseline"] : ["baseline", "candidate"],
            (testCase.CriticalExpectations ?? []).Select(check => check.Id).Order(StringComparer.Ordinal).ToArray(),
            baseline, candidate, status, lost);
    }

    internal static ExperimentReport Summarize(PromptAbPlan.Experiment experiment, Pair[] cases)
    {
        Pair[] comparable = cases.Where(pair => pair.Status != "incomparable").ToArray();
        Aggregate baseline = SummarizeArm(comparable.Select(pair => pair.Baseline).ToArray());
        Aggregate candidate = SummarizeArm(comparable.Select(pair => pair.Candidate).ToArray());
        string recommendation;
        if (cases.Any(pair => pair.Status == "incomparable"))
            recommendation = "inconclusive";
        else if (cases.Any(pair => pair.Status != "comparable-no-regression"))
            recommendation = "retain-baseline";
        else if (cases.Length < 3 || cases.All(pair => pair.CriticalExpectationIds.Length == 0))
            recommendation = "insufficient-evidence";
        else if (candidate.MeanStructural > baseline.MeanStructural || candidate.MeanSemantic > baseline.MeanSemantic
                 || (candidate.EstimatedUsd is not null && baseline.EstimatedUsd is not null
                     && candidate.EstimatedUsd < baseline.EstimatedUsd))
            recommendation = "candidate-for-owner-review";
        else
            recommendation = "no-demonstrated-improvement";

        return new ExperimentReport(experiment.Agent.ToString(), experiment.BaselineKey, experiment.CandidateKey,
            cases, baseline, candidate, recommendation);
    }

    internal static decimal? EstimateUsd(PromptAbRunner.Target target, PromptAbCompletion.Usage? usage)
    {
        if (usage is not { InputTokens: int input, OutputTokens: int output } || input < 0 || output < 0
            || target.InputUsdPerMillion is not decimal inRate || target.OutputUsdPerMillion is not decimal outRate)
            return null;

        return (input * inRate + output * outRate) / 1_000_000m;
    }

    private static Aggregate SummarizeArm(Arm[] arms)
    {
        Score[] scores = arms.Select(arm => arm.Quality).OfType<Score>().ToArray();
        int usageCases = arms.Count(arm => arm.Usage is { InputTokens: >= 0, OutputTokens: >= 0 });
        bool completeUsage = arms.Length > 0 && usageCases == arms.Length;
        bool completeCost = arms.Length > 0 && arms.All(arm => arm.EstimatedUsd is not null);
        return new Aggregate(scores.Length, scores.Length > 0 ? scores.Average(s => s.Structural) : null,
            scores.Length > 0 ? scores.Average(s => s.Semantic) : null, usageCases,
            completeUsage ? arms.Sum(arm => arm.Usage!.InputTokens!.Value) : null,
            completeUsage ? arms.Sum(arm => arm.Usage!.OutputTokens!.Value) : null,
            completeCost ? arms.Sum(arm => arm.EstimatedUsd!.Value) : null);
    }
}
