using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

/// <summary>FND-148: project a sealed operational dependency graph into a bounded concentration scenario.</summary>
public static class OperationalDependencyConcentrationGraphScenarioBuilder
{
    public const int DefaultMaxContingencies = 16;

    public sealed record BuildResult(
        OperationalDependencyConcentrationPreviewRequest? Request,
        IReadOnlyList<string> CompletenessGaps);

    public static BuildResult? TryBuild(
        OperationalDependencyGraph graph,
        int maxContingencies = DefaultMaxContingencies,
        IReadOnlyList<IReadOnlyList<string>>? additionalContingencies = null,
        bool includeAutoN2Contingencies = false)
    {
        ArgumentNullException.ThrowIfNull(graph);

        if (graph.Nodes.Count is < 1 or > 128 || maxContingencies is < 0 or > 24)
        {
            return null;
        }

        List<string> completenessGaps = [];
        bool topologyComplete = true;

        if (graph.Discovery is { PartialCollection: true })
        {
            topologyComplete = false;
            completenessGaps.Add("partial_collection");
        }

        if (graph.Discovery is { PermissionGap: true })
        {
            topologyComplete = false;
            completenessGaps.Add("permission_gap");
        }

        if (graph.Discovery is { UnsupportedResources: true })
        {
            topologyComplete = false;
            completenessGaps.Add("unsupported_resources");
        }

        HashSet<string> criticalIds = graph.Nodes
            .Where(node => node.Criticality == OperationalDependencyCriticality.Critical)
            .Select(node => node.Id)
            .ToHashSet(StringComparer.Ordinal);

        Dictionary<string, Dictionary<string, List<string>>> groupMaps = graph.Nodes
            .ToDictionary(node => node.Id, _ => new Dictionary<string, List<string>>(StringComparer.Ordinal), StringComparer.Ordinal);

        foreach (OperationalDependencyEdge edge in SelectRecordedRequiredEdges(graph))
        {
            if (!groupMaps.TryGetValue(edge.DependentId, out Dictionary<string, List<string>>? groups))
            {
                continue;
            }

            string groupKey = string.IsNullOrWhiteSpace(edge.Semantics.AlternativeGroup)
                ? $"{edge.DependencyId}:{edge.Kind}"
                : edge.Semantics.AlternativeGroup;

            if (!groups.TryGetValue(groupKey, out List<string>? alternatives))
            {
                alternatives = [];
                groups[groupKey] = alternatives;
            }

            if (!alternatives.Contains(edge.DependencyId))
            {
                alternatives.Add(edge.DependencyId);
            }
        }

        List<OperationalDependencyConcentrationPreviewNode> previewNodes = graph.Nodes
            .Select(node => new OperationalDependencyConcentrationPreviewNode
            {
                Id = node.Id,
                Critical = criticalIds.Contains(node.Id),
                Requires = groupMaps[node.Id].Values
                    .Select(group => group.Order(StringComparer.Ordinal).ToList())
                    .OrderBy(group => group[0], StringComparer.Ordinal)
                    .ToList(),
            })
            .OrderBy(node => node.Id, StringComparer.Ordinal)
            .ToList();

        Dictionary<string, int> criticalFanIn = new(StringComparer.Ordinal);

        foreach (OperationalDependencyEdge edge in SelectRecordedRequiredEdges(graph))
        {
            if (!criticalIds.Contains(edge.DependentId))
            {
                continue;
            }

            criticalFanIn[edge.DependencyId] = criticalFanIn.GetValueOrDefault(edge.DependencyId) + 1;
        }

        HashSet<string> nodeIds = graph.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        List<string> fanInOrder = criticalFanIn
            .OrderByDescending(row => row.Value)
            .ThenBy(row => row.Key, StringComparer.Ordinal)
            .Select(row => row.Key)
            .ToList();

        int n1Budget = includeAutoN2Contingencies
            ? Math.Min(maxContingencies, Math.Max(1, maxContingencies / 2))
            : maxContingencies;

        List<OperationalDependencyConcentrationPreviewContingency> contingencies = fanInOrder
            .Take(n1Budget)
            .Select(id => new OperationalDependencyConcentrationPreviewContingency
            {
                UnavailableDependencyIds = [id],
            })
            .ToList();

        if (includeAutoN2Contingencies)
        {
            AppendAutoN2Contingencies(contingencies, fanInOrder, maxContingencies);
        }

        if (additionalContingencies is not null)
        {
            foreach (IReadOnlyList<string> row in additionalContingencies)
            {
                if (row is null || row.Count is < 1 or > 2)
                {
                    return null;
                }

                List<string> ids = row.Where(id => nodeIds.Contains(id)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

                if (ids.Count != row.Count)
                {
                    return null;
                }

                contingencies.Add(new OperationalDependencyConcentrationPreviewContingency
                {
                    UnavailableDependencyIds = ids,
                });
            }
        }

        contingencies = DeduplicateContingencies(contingencies).Take(24).ToList();

        if (contingencies.Count == 0)
        {
            completenessGaps.Add("no_critical_dependency_edges");

            return new BuildResult(null, completenessGaps);
        }

        OperationalDependencyConcentrationPreviewRequest request = new()
        {
            TopologyComplete = topologyComplete,
            Nodes = previewNodes,
            Contingencies = contingencies,
        };

        return new BuildResult(request, completenessGaps);
    }

    private static void AppendAutoN2Contingencies(
        List<OperationalDependencyConcentrationPreviewContingency> contingencies,
        IReadOnlyList<string> fanInOrder,
        int maxContingencies)
    {
        List<string> pairCandidates = fanInOrder.Take(8).ToList();

        for (int left = 0; left < pairCandidates.Count && contingencies.Count < maxContingencies; left++)
        {
            for (int right = left + 1; right < pairCandidates.Count && contingencies.Count < maxContingencies; right++)
            {
                contingencies.Add(new OperationalDependencyConcentrationPreviewContingency
                {
                    UnavailableDependencyIds =
                    [
                        pairCandidates[left],
                        pairCandidates[right],
                    ],
                });
            }
        }
    }

    private static List<OperationalDependencyConcentrationPreviewContingency> DeduplicateContingencies(
        IReadOnlyList<OperationalDependencyConcentrationPreviewContingency> rows)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        List<OperationalDependencyConcentrationPreviewContingency> result = [];

        foreach (OperationalDependencyConcentrationPreviewContingency row in rows)
        {
            string key = string.Join('|', row.UnavailableDependencyIds.Order(StringComparer.Ordinal));

            if (seen.Add(key))
            {
                result.Add(row);
            }
        }

        return result;
    }

    private static IEnumerable<OperationalDependencyEdge> SelectRecordedRequiredEdges(OperationalDependencyGraph graph) =>
        graph.Edges.Where(edge => edge.Evidence.Source == graph.Snapshot
            && edge.Evidence.Provenance == ProvenanceKind.ObservedFact
            && edge.Semantics.Requirement == OperationalDependencyRequirement.Required
            && edge.Semantics.Alternative == OperationalDependencyAlternative.Unspecified
            && string.IsNullOrWhiteSpace(edge.Semantics.ActivationCondition));
}