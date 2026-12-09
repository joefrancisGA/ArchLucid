using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>Deterministic FND-142 symptom correlation for shared-cause candidates (never promotes to confirmed).</summary>
public static class SystemicRootCauseFindingCorrelator
{
    public sealed class CorrelationContext
    {
        public GraphSnapshot? GraphSnapshot
        {
            get;
            init;
        }

        public IReadOnlyList<Finding> Findings
        {
            get;
            init;
        } = [];

        public IReadOnlyList<AzureInventoryResourceRecord> InventoryResources
        {
            get;
            init;
        } = [];

        public IReadOnlyList<SecurityEvidencePathWithHops> AttackPaths
        {
            get;
            init;
        } = [];
    }

    public static void ApplyCorrelations(
        IList<SystemicRootCauseCandidate> candidates,
        IReadOnlyList<DeploymentConfigurationProvenanceGraph> provenanceGraphs,
        CorrelationContext context)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(provenanceGraphs);
        ArgumentNullException.ThrowIfNull(context);

        if (candidates.Count == 0)
        {
            return;
        }

        Dictionary<string, string> provenanceNodeIdToArmId = BuildProvenanceObservedArmIndex(provenanceGraphs);
        Dictionary<string, HashSet<Guid>> armToCloudResourceId = BuildArmToCloudResourceIndex(context.InventoryResources);

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            HashSet<string> affectedArmIds = CollectAffectedArmIds(candidate, provenanceNodeIdToArmId);

            if (affectedArmIds.Count == 0)
            {
                continue;
            }

            candidate.CorrelatedFindingIds = CorrelateFindings(affectedArmIds, context).Order(StringComparer.Ordinal).ToList();
            candidate.CorrelatedAttackPathIds = CorrelateAttackPaths(affectedArmIds, armToCloudResourceId, context)
                .Order(StringComparer.Ordinal)
                .ToList();

            if (candidate.AffectedObservedRuntimeNodeIds.Count > 0 && candidate.CorrelatedFindingIds.Count == 0)
            {
                AddAttributionGap(candidate, "finding_correlation_absent");
            }

            if (candidate.AffectedObservedRuntimeNodeIds.Count > 0
                && context.AttackPaths.Count > 0
                && candidate.CorrelatedAttackPathIds.Count == 0)
            {
                AddAttributionGap(candidate, "attack_path_commonality_absent");
            }
        }
    }

    private static List<string> CorrelateFindings(HashSet<string> affectedArmIds, CorrelationContext context)
    {
        if (context.Findings.Count == 0)
        {
            return [];
        }

        List<string> findingIds = [];

        foreach (Finding finding in context.Findings)
        {
            if (string.IsNullOrWhiteSpace(finding.FindingId))
            {
                continue;
            }

            foreach (string armId in affectedArmIds)
            {
                HashSet<string> relatedNodeIds = BuildRelatedGraphNodeIds(context.GraphSnapshot, armId);

                if (FindingReferencesArm(finding, relatedNodeIds, armId))
                {
                    findingIds.Add(finding.FindingId);

                    break;
                }
            }
        }

        return findingIds.Distinct(StringComparer.Ordinal).ToList();
    }

    private static List<string> CorrelateAttackPaths(
        HashSet<string> affectedArmIds,
        Dictionary<string, HashSet<Guid>> armToCloudResourceId,
        CorrelationContext context)
    {
        if (context.AttackPaths.Count == 0)
        {
            return [];
        }

        HashSet<Guid> affectedCloudResourceIds = [];

        foreach (string armId in affectedArmIds)
        {
            if (!armToCloudResourceId.TryGetValue(armId, out HashSet<Guid>? cloudIds))
            {
                continue;
            }

            foreach (Guid cloudId in cloudIds)
            {
                if (cloudId != Guid.Empty)
                {
                    affectedCloudResourceIds.Add(cloudId);
                }
            }
        }

        if (affectedCloudResourceIds.Count == 0)
        {
            return [];
        }

        List<string> pathIds = [];

        foreach (SecurityEvidencePathWithHops pathWithHops in context.AttackPaths)
        {
            bool touchesAffectedResource = pathWithHops.Hops.Any(hop =>
                hop.CloudResourceId is Guid cloudResourceId
                && cloudResourceId != Guid.Empty
                && affectedCloudResourceIds.Contains(cloudResourceId));

            if (touchesAffectedResource)
            {
                pathIds.Add(pathWithHops.Path.PathId.ToString("D"));
            }
        }

        return pathIds.Distinct(StringComparer.Ordinal).ToList();
    }

    private static HashSet<string> CollectAffectedArmIds(
        SystemicRootCauseCandidate candidate,
        IReadOnlyDictionary<string, string> provenanceNodeIdToArmId)
    {
        HashSet<string> armIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (string observedNodeId in candidate.AffectedObservedRuntimeNodeIds)
        {
            if (provenanceNodeIdToArmId.TryGetValue(observedNodeId, out string? armId)
                && !string.IsNullOrWhiteSpace(armId))
            {
                armIds.Add(armId);
            }
        }

        return armIds;
    }

    private static Dictionary<string, string> BuildProvenanceObservedArmIndex(
        IReadOnlyList<DeploymentConfigurationProvenanceGraph> graphs)
    {
        Dictionary<string, string> index = new(StringComparer.Ordinal);

        foreach (DeploymentConfigurationProvenanceGraph graph in graphs)
        {
            foreach (ArchitectureLinkageNode node in graph.Nodes)
            {
                if (!string.Equals(
                        node.Type,
                        ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(node.Id) && !string.IsNullOrWhiteSpace(node.ReferenceId))
                {
                    index[node.Id] = node.ReferenceId.Trim();
                }
            }
        }

        return index;
    }

    private static Dictionary<string, HashSet<Guid>> BuildArmToCloudResourceIndex(
        IReadOnlyList<AzureInventoryResourceRecord> resources)
    {
        Dictionary<string, HashSet<Guid>> index = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourceRecord resource in resources)
        {
            if (string.IsNullOrWhiteSpace(resource.AzureResourceId)
                || resource.CloudResourceId is not Guid cloudResourceId
                || cloudResourceId == Guid.Empty)
            {
                continue;
            }

            string normalizedArm = ArmResourceIdNormalizer.Normalize(resource.AzureResourceId);

            if (!index.TryGetValue(normalizedArm, out HashSet<Guid>? cloudIds))
            {
                cloudIds = new HashSet<Guid>();
                index[normalizedArm] = cloudIds;
            }

            cloudIds.Add(cloudResourceId);
        }

        return index;
    }

    private static HashSet<string> BuildRelatedGraphNodeIds(GraphSnapshot? graphSnapshot, string externalResourceId)
    {
        HashSet<string> nodeIds = new(StringComparer.OrdinalIgnoreCase);

        if (graphSnapshot is null || string.IsNullOrWhiteSpace(externalResourceId))
        {
            return nodeIds;
        }

        foreach (GraphNode node in graphSnapshot.Nodes)
        {
            if (GraphNodeReferencesResource(node, externalResourceId))
            {
                nodeIds.Add(node.NodeId);
            }
        }

        return nodeIds;
    }

    private static bool FindingReferencesArm(Finding finding, HashSet<string> relatedNodeIds, string externalResourceId)
    {
        if (relatedNodeIds.Count > 0
            && finding.RelatedNodeIds.Any(nodeId => relatedNodeIds.Contains(nodeId)))
        {
            return true;
        }

        if (ContainsResourceId(finding.Title, externalResourceId)
            || ContainsResourceId(finding.Rationale, externalResourceId))
        {
            return true;
        }

        return finding.Properties.Values.Any(value => ContainsResourceId(value, externalResourceId));
    }

    private static bool GraphNodeReferencesResource(GraphNode node, string externalResourceId)
    {
        if (string.Equals(node.SourceId, externalResourceId, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (KeyValuePair<string, string> property in node.Properties)
        {
            if (ContainsResourceId(property.Value, externalResourceId))
            {
                return true;
            }
        }

        return ContainsResourceId(node.Label, externalResourceId);
    }

    private static bool ContainsResourceId(string? text, string resourceId)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(resourceId))
        {
            return false;
        }

        for (int start = 0; start <= text.Length - resourceId.Length;)
        {
            int index = text.IndexOf(resourceId, start, StringComparison.OrdinalIgnoreCase);

            if (index < 0)
            {
                return false;
            }

            bool startBoundary = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            int endIndex = index + resourceId.Length;
            bool endBoundary = endIndex == text.Length || !char.IsLetterOrDigit(text[endIndex]);

            if (startBoundary && endBoundary)
            {
                return true;
            }

            start = index + 1;
        }

        return false;
    }

    private static void AddAttributionGap(SystemicRootCauseCandidate candidate, string gap)
    {
        if (!candidate.AttributionGaps.Contains(gap, StringComparer.Ordinal))
        {
            candidate.AttributionGaps.Add(gap);
        }
    }
}