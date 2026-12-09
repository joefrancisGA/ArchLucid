using System.Security.Cryptography;
using System.Text;

using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>
///     Deterministic FND-142 candidate identification from FND-141 deployment provenance. Correlation across module
///     instances is never promoted to confirmed cause without external verification.
/// </summary>
public static class DeploymentProvenanceSystemicRootCauseAnalyzer
{
    public const string SharedCauseKindTerraformModuleInstance = "terraformModuleInstance";

    public static IReadOnlyList<SystemicRootCauseCandidate> IdentifyCandidates(
        IReadOnlyList<DeploymentConfigurationProvenanceGraph> graphs)
    {
        ArgumentNullException.ThrowIfNull(graphs);

        if (graphs.Count == 0)
        {
            return [];
        }

        List<SystemicRootCauseCandidate> candidates = [];

        foreach (DeploymentConfigurationProvenanceGraph graph in graphs)
        {
            candidates.AddRange(IdentifyCandidatesForGraph(graph));
        }

        return candidates
            .OrderBy(static c => c.CandidateId, StringComparer.Ordinal)
            .ToList();
    }

    private static IEnumerable<SystemicRootCauseCandidate> IdentifyCandidatesForGraph(
        DeploymentConfigurationProvenanceGraph graph)
    {
        Dictionary<string, ArchitectureLinkageNode> nodesById = graph.Nodes
            .ToDictionary(static n => n.Id, static n => n, StringComparer.Ordinal);

        Dictionary<string, List<ArchitectureLinkageEdge>> deployedByToModule = graph.Edges
            .Where(static e =>
                string.Equals(
                    e.Type,
                    ArchitectureLinkageKinds.DeploymentConfiguration.Edges.DeployedBy,
                    StringComparison.Ordinal))
            .GroupBy(static e => e.ToNodeId, StringComparer.Ordinal)
            .ToDictionary(static g => g.Key, static g => g.ToList(), StringComparer.Ordinal);

        Dictionary<string, List<ArchitectureLinkageEdge>> observedFromByTerraform = graph.Edges
            .Where(static e =>
                string.Equals(
                    e.Type,
                    ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ObservedFrom,
                    StringComparison.Ordinal))
            .GroupBy(static e => e.ToNodeId, StringComparer.Ordinal)
            .ToDictionary(static g => g.Key, static g => g.ToList(), StringComparer.Ordinal);

        foreach ((string moduleNodeId, List<ArchitectureLinkageEdge> deployedByEdges) in deployedByToModule)
        {
            if (deployedByEdges.Count < 2)
            {
                continue;
            }

            if (!nodesById.TryGetValue(moduleNodeId, out ArchitectureLinkageNode? moduleNode))
            {
                continue;
            }

            if (!string.Equals(
                    moduleNode.Type,
                    ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformModuleInstance,
                    StringComparison.Ordinal))
            {
                continue;
            }

            List<string> terraformResourceNodeIds = deployedByEdges
                .Select(static e => e.FromNodeId)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(static id => id, StringComparer.Ordinal)
                .ToList();

            List<string> observedRuntimeNodeIds = [];

            foreach (string terraformNodeId in terraformResourceNodeIds)
            {
                if (!observedFromByTerraform.TryGetValue(terraformNodeId, out List<ArchitectureLinkageEdge>? observedEdges))
                {
                    continue;
                }

                foreach (ArchitectureLinkageEdge observedEdge in observedEdges)
                {
                    if (!observedRuntimeNodeIds.Contains(observedEdge.FromNodeId, StringComparer.Ordinal))
                    {
                        observedRuntimeNodeIds.Add(observedEdge.FromNodeId);
                    }
                }
            }

            observedRuntimeNodeIds.Sort(StringComparer.Ordinal);

            List<string> attributionGaps = [];

            if (observedRuntimeNodeIds.Count == 0)
            {
                attributionGaps.Add("runtime_observation_absent");
            }

            if (graph.LineageGaps.Count > 0)
            {
                attributionGaps.Add("deployment_provenance_gaps_present");
            }

            string candidateId = BuildCandidateId(
                graph.DeclarationId,
                moduleNode.ReferenceId,
                terraformResourceNodeIds);

            yield return new SystemicRootCauseCandidate
            {
                CandidateId = candidateId,
                AttributionStatus = SystemicRootCauseAttributionStatus.Candidate,
                SharedCauseKind = SharedCauseKindTerraformModuleInstance,
                SourceDeclarationId = graph.DeclarationId,
                SharedModuleNodeId = moduleNodeId,
                SharedModuleReferenceId = moduleNode.ReferenceId,
                AffectedTerraformResourceNodeIds = terraformResourceNodeIds,
                AffectedObservedRuntimeNodeIds = observedRuntimeNodeIds,
                EvidenceEdgeIds = deployedByEdges.Select(static e => e.Id).Order(StringComparer.Ordinal).ToList(),
                AttributionGaps = attributionGaps,
            };
        }
    }

    private static string BuildCandidateId(
        string declarationId,
        string moduleReferenceId,
        IReadOnlyList<string> terraformResourceNodeIds)
    {
        StringBuilder builder = new();
        builder.Append(declarationId.Trim().ToLowerInvariant());
        builder.Append('|');
        builder.Append(moduleReferenceId.Trim().ToLowerInvariant());
        builder.Append('|');

        foreach (string resourceNodeId in terraformResourceNodeIds)
        {
            builder.Append(resourceNodeId.Trim().ToLowerInvariant());
            builder.Append(';');
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}