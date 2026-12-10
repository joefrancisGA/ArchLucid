using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>Re-simulates shared FND-148 contingency deltas against each layer option's graph touch set.</summary>
internal static class SystemicRootCausePortfolioPerOptionConcentrationSimulator
{
    internal const int MaxMatchedDeltasPerOption = 4;

    internal const int MaxOptions = 12;

    internal static List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> Simulate(
        IReadOnlyList<PortfolioOptionAssessment> options,
        OperationalDependencyGraph? graph,
        IReadOnlyList<SystemicRootCausePortfolioConcentrationContingencyDelta> globalDeltas,
        SystemicRootCausePortfolioLayerOptionResourceBindingIndex bindingIndex)
    {
        if (graph is null
            || globalDeltas.Count == 0
            || !bindingIndex.HasDistinctResourceBindings())
        {
            return [];
        }

        List<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> simulations = [];
        int optionCount = 0;

        foreach (PortfolioOptionAssessment option in options.OrderBy(static row => row.OptionId, StringComparer.Ordinal))
        {
            if (optionCount >= MaxOptions)
            {
                break;
            }

            if (!bindingIndex.TryGetResourceKeys(option.OptionId, out HashSet<string> resourceKeys))
            {
                continue;
            }

            optionCount++;

            SystemicRootCausePortfolioOptionConcentrationContingencySimulation simulation = SimulateOption(
                option.OptionId,
                graph,
                globalDeltas,
                resourceKeys);

            simulations.Add(simulation);
        }

        if (simulations.Count < 2)
        {
            return [];
        }

        if (!HasDistinctSimulationOutcomes(simulations))
        {
            return [];
        }

        return simulations;
    }

    private static SystemicRootCausePortfolioOptionConcentrationContingencySimulation SimulateOption(
        string optionId,
        OperationalDependencyGraph graph,
        IReadOnlyList<SystemicRootCausePortfolioConcentrationContingencyDelta> globalDeltas,
        HashSet<string> resourceKeys)
    {
        HashSet<string> optionNodes =
            SecondOrderRiskPortfolioGraphResourceNodeBinding.ResolveNodesForResources(graph, resourceKeys);

        HashSet<string> touchNodes = BuildTouchNodes(graph, optionNodes);
        List<SystemicRootCausePortfolioConcentrationContingencyDelta> matched = [];
        List<string> evidenceGaps = [];

        if (resourceKeys.Count > 0 && optionNodes.Count == 0)
        {
            evidenceGaps.Add("portfolio_option_graph_resources_unmapped");
        }

        foreach (SystemicRootCausePortfolioConcentrationContingencyDelta delta in globalDeltas)
        {
            if (!DeltaTouchesOption(delta, touchNodes))
            {
                continue;
            }

            matched.Add(delta);

            if (matched.Count >= MaxMatchedDeltasPerOption)
            {
                break;
            }
        }

        return new SystemicRootCausePortfolioOptionConcentrationContingencySimulation
        {
            OptionId = optionId,
            MatchedContingencyDeltas = matched,
            EvidenceGaps = evidenceGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
        };
    }

    private static bool DeltaTouchesOption(
        SystemicRootCausePortfolioConcentrationContingencyDelta delta,
        HashSet<string> touchNodes)
    {
        foreach (string dependencyId in delta.UnavailableDependencyIds)
        {
            if (string.IsNullOrWhiteSpace(dependencyId))
            {
                continue;
            }

            if (touchNodes.Contains(dependencyId.Trim()))
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<string> BuildTouchNodes(
        OperationalDependencyGraph graph,
        HashSet<string> optionNodes)
    {
        HashSet<string> touch = new(optionNodes, StringComparer.Ordinal);

        foreach (OperationalDependencyEdge edge in graph.Edges)
        {
            if (optionNodes.Contains(edge.DependentId))
            {
                touch.Add(edge.DependencyId);
            }

            if (optionNodes.Contains(edge.DependencyId))
            {
                touch.Add(edge.DependentId);
            }
        }

        return touch;
    }

    private static bool HasDistinctSimulationOutcomes(
        IReadOnlyList<SystemicRootCausePortfolioOptionConcentrationContingencySimulation> simulations)
    {
        HashSet<string> signatures = new(StringComparer.Ordinal);

        foreach (SystemicRootCausePortfolioOptionConcentrationContingencySimulation simulation in simulations)
        {
            string signature = FormattableString.Invariant(
                $"{simulation.MatchedContingencyDeltas.Count}:{string.Join('|', simulation.MatchedContingencyDeltas.Select(Signature))}:{string.Join(',', simulation.EvidenceGaps)}");

            signatures.Add(signature);

            if (signatures.Count >= 2)
            {
                return true;
            }
        }

        return false;
    }

    private static string Signature(SystemicRootCausePortfolioConcentrationContingencyDelta delta) =>
        $"{string.Join(',', delta.UnavailableDependencyIds)}>{string.Join(',', delta.DefiniteNewCriticalOutages)}";
}