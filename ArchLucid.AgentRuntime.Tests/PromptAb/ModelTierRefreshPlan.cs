using System.Text.Json.Serialization;

using ArchLucid.AgentRuntime.Prompts;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.GoldenCorpus;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

internal sealed record ModelTierRefreshPlan(
    int SchemaVersion, LlmModelTier? Tier, ModelTierRefreshPlan.DeploymentPin Incumbent,
    ModelTierRefreshPlan.DeploymentPin Challenger, ModelTierRefreshPlan.DecisionPolicy Policy,
    ModelTierRefreshPlan.AgentCases[] Agents)
{
    internal enum Benefit { Cost, Latency, Quality }

    internal sealed record DeploymentPin(
        string Deployment, string ModelId, decimal InputUsdPerMillion, decimal OutputUsdPerMillion)
    {
        internal PromptAbRunner.Target ToTarget(IAgentCompletionClient client) =>
            new(Deployment, ModelId, InputUsdPerMillion, OutputUsdPerMillion, client);
    }

    internal sealed record DecisionPolicy(
        Benefit? PrimaryBenefit, decimal MinimumBenefit, decimal MaximumCostRatio, decimal MaximumLatencyRatio);

    internal sealed record AgentCases(
        AgentType Agent, string PromptKey, PromptAbPlan.Case[] Cases, string? SystemPrompt = null);

    internal static (ModelTierRefreshPlan Plan, string PlanSha256) Read(string path)
    {
        var (plan, digest) = PromptAbPlan.ReadBounded<ModelTierRefreshPlan>(path,
            new JsonStringEnumConverter<Benefit>(allowIntegerValues: false));
        plan.ValidatePinsAndPolicy();
        return (plan, digest);
    }

    internal void ValidatePinsAndPolicy()
    {
        if (SchemaVersion != 1 || Tier is not { } tier || !Enum.IsDefined(tier)
            || !ValidPin(Incumbent) || !ValidPin(Challenger)
            || string.Equals(Incumbent.Deployment, Challenger.Deployment, StringComparison.OrdinalIgnoreCase)
            || string.Equals(Incumbent.ModelId, Challenger.ModelId, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Select one tier and two distinct test deployments with distinct pinned model IDs and positive token rates.");

        if (Policy is null || Policy.PrimaryBenefit is not { } benefit || !Enum.IsDefined(benefit)
            || Policy.MinimumBenefit is <= 0 or >= 1 || Policy.MaximumCostRatio is <= 0 or > 4
            || Policy.MaximumLatencyRatio is <= 0 or > 4)
            throw new InvalidOperationException("Set a primary benefit, a minimum in (0, 1), and positive cost and latency ratios up to 4.");

        if (Agents is null || Agents.Length is < 1 or > 4
            || Agents.Any(a => a is null || !Enum.IsDefined(a.Agent) || !PromptAbPlan.IsKey(a.PromptKey))
            || Agents.Select(a => a.Agent).Distinct().Count() != Agents.Length)
            throw new InvalidOperationException("Select distinct prompt-backed agents and name their fixed prompts.");
    }

    internal async Task<PromptAbPlan.Experiment[]> PrepareAsync(GoldenCohortDocument cohort, CancellationToken cancellationToken)
    {
        ValidatePinsAndPolicy();
        IAgentSystemPromptCatalog catalog = AgentPromptCatalogTestFactory.Create();
        List<PromptAbPlan.Experiment> experiments = [];
        foreach (AgentCases agent in Agents)
        {
            string text = agent.SystemPrompt
                ?? (await catalog.ResolveAsync(agent.Agent, cancellationToken: cancellationToken)).Text;
            experiments.Add(new PromptAbPlan.Experiment(agent.Agent, agent.PromptKey, agent.PromptKey, text, agent.Cases, text));
        }

        // The existing harness owns input validation, critical expectations and the shared call budget.
        PromptAbPlan shape = new(SchemaVersion, Incumbent.Deployment, Incumbent.ModelId, experiments.ToArray(),
            Incumbent.InputUsdPerMillion, Incumbent.OutputUsdPerMillion);
        shape.Validate(cohort, fixedPrompt: true);
        return shape.Experiments;
    }

    private static bool ValidPin(DeploymentPin? pin) =>
        pin is { InputUsdPerMillion: > 0 and <= 1000, OutputUsdPerMillion: > 0 and <= 1000 }
        && PromptAbPlan.IsKey(pin.Deployment) && PromptAbPlan.IsKey(pin.ModelId);
}
