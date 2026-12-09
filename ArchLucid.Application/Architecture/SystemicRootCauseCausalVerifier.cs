using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>
///     Deterministic FND-142 property-level checks and conservative attribution rollup. Correlation alone never
///     promotes a cause to <see cref="SystemicRootCauseAttributionStatus.Confirmed" />.
/// </summary>
public static class SystemicRootCauseCausalVerifier
{
    public sealed class VerificationContext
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

        public IReadOnlyList<SecurityEvidenceCutPointRecord> CutPoints
        {
            get;
            init;
        } = [];
    }

    public static void ApplyVerification(
        IList<SystemicRootCauseCandidate> candidates,
        IReadOnlyList<DeploymentConfigurationProvenanceGraph> provenanceGraphs,
        VerificationContext context)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(provenanceGraphs);
        ArgumentNullException.ThrowIfNull(context);

        if (candidates.Count == 0)
        {
            return;
        }

        Dictionary<string, DeploymentConfigurationProvenanceGraph> graphsByDeclaration = provenanceGraphs
            .ToDictionary(static g => g.DeclarationId, static g => g, StringComparer.Ordinal);

        Dictionary<string, string> provenanceNodeIdToArmId = BuildProvenanceObservedArmIndex(provenanceGraphs);
        Dictionary<string, Finding> findingsById = context.Findings
            .Where(static f => !string.IsNullOrWhiteSpace(f.FindingId))
            .GroupBy(static f => f.FindingId, StringComparer.Ordinal)
            .ToDictionary(static g => g.Key, static g => g.First(), StringComparer.Ordinal);

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            if (!graphsByDeclaration.TryGetValue(candidate.SourceDeclarationId, out DeploymentConfigurationProvenanceGraph? graph))
            {
                graph = provenanceGraphs.FirstOrDefault();

                if (graph is null)
                {
                    continue;
                }
            }

            Dictionary<string, ArchitectureLinkageNode> nodesById = graph.Nodes
                .ToDictionary(static n => n.Id, static n => n, StringComparer.Ordinal);

            HashSet<string> searchableArmIds = BuildSearchableArmIds(provenanceGraphs, context.GraphSnapshot);

            List<SystemicRootCauseCausalVerificationMarker> markers =
            [
                EvaluateModuleAddressUniformity(candidate, nodesById),
                EvaluateRuntimeObservationCoverage(candidate, graph),
                EvaluateSymptomResourceAlignment(
                    candidate,
                    context,
                    provenanceNodeIdToArmId,
                    searchableArmIds,
                    findingsById),
                EvaluateModuleVersionPresence(candidate, graph),
            ];

            candidate.CausalVerificationMarkers = markers
                .OrderBy(static m => m.PropertyKey, StringComparer.Ordinal)
                .ToList();

            candidate.CorrelatedCutPointIds = CorrelateCutPoints(candidate, context.CutPoints)
                .Order(StringComparer.Ordinal)
                .ToList();

            if (candidate.CorrelatedAttackPathIds.Count > 0
                && context.CutPoints.Count > 0
                && candidate.CorrelatedCutPointIds.Count == 0)
            {
                AddAttributionGap(candidate, "cut_point_commonality_absent");
            }

            candidate.AttributionStatus = RollupAttributionStatus(candidate, markers);
        }
    }

    private static SystemicRootCauseCausalVerificationMarker EvaluateModuleAddressUniformity(
        SystemicRootCauseCandidate candidate,
        IReadOnlyDictionary<string, ArchitectureLinkageNode> nodesById)
    {
        HashSet<string> moduleAddresses = new(StringComparer.OrdinalIgnoreCase);
        int missing = 0;

        foreach (string terraformNodeId in candidate.AffectedTerraformResourceNodeIds)
        {
            if (!nodesById.TryGetValue(terraformNodeId, out ArchitectureLinkageNode? node))
            {
                missing++;

                continue;
            }

            if (!node.Metadata.TryGetValue("moduleAddress", out string? moduleAddress)
                || string.IsNullOrWhiteSpace(moduleAddress))
            {
                missing++;

                continue;
            }

            moduleAddresses.Add(moduleAddress.Trim());
        }

        if (moduleAddresses.Count == 0)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.ModuleAddressUniformity,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                "No moduleAddress metadata on affected Terraform resources.",
                []);
        }

        if (moduleAddresses.Count > 1)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.ModuleAddressUniformity,
                SystemicRootCauseCausalVerificationStatus.Refuted,
                "Affected resources were deployed from divergent module instance addresses.",
                candidate.EvidenceEdgeIds);
        }

        string status = missing > 0
            ? SystemicRootCauseCausalVerificationStatus.Inconclusive
            : SystemicRootCauseCausalVerificationStatus.Verified;

        string rationale = missing > 0
            ? "Uniform module address among resources with metadata; some resources lack moduleAddress."
            : "All affected Terraform resources share the same module instance address.";

        return BuildMarker(
            candidate.CandidateId,
            SystemicRootCauseCausalPropertyKeys.ModuleAddressUniformity,
            status,
            rationale,
            candidate.EvidenceEdgeIds);
    }

    private static SystemicRootCauseCausalVerificationMarker EvaluateRuntimeObservationCoverage(
        SystemicRootCauseCandidate candidate,
        DeploymentConfigurationProvenanceGraph graph)
    {
        int terraformCount = candidate.AffectedTerraformResourceNodeIds.Count;
        int observedCount = candidate.AffectedObservedRuntimeNodeIds.Count;

        if (terraformCount == 0)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.RuntimeObservationCoverage,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                "No Terraform resources linked to the shared module candidate.",
                []);
        }

        if (observedCount == 0)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.RuntimeObservationCoverage,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                "Runtime ARM observations are absent for all Terraform resources.",
                []);
        }

        if (observedCount < terraformCount)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.RuntimeObservationCoverage,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                $"Partial runtime observation ({observedCount}/{terraformCount} resources).",
                candidate.EvidenceEdgeIds);
        }

        if (graph.LineageGaps.Count > 0)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.RuntimeObservationCoverage,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                "Full observedFrom links present but deployment provenance gaps remain on the declaration graph.",
                candidate.EvidenceEdgeIds);
        }

        return BuildMarker(
            candidate.CandidateId,
            SystemicRootCauseCausalPropertyKeys.RuntimeObservationCoverage,
            SystemicRootCauseCausalVerificationStatus.Verified,
            "Every affected Terraform resource has a pinned observed runtime ARM id.",
            candidate.EvidenceEdgeIds);
    }

    private static SystemicRootCauseCausalVerificationMarker EvaluateSymptomResourceAlignment(
        SystemicRootCauseCandidate candidate,
        VerificationContext context,
        IReadOnlyDictionary<string, string> provenanceNodeIdToArmId,
        IReadOnlySet<string> searchableArmIds,
        IReadOnlyDictionary<string, Finding> findingsById)
    {
        if (candidate.CorrelatedFindingIds.Count == 0)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.SymptomResourceAlignment,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                "No correlated findings to align with affected runtime resources.",
                []);
        }

        HashSet<string> affectedArmIds = CollectAffectedArmIds(candidate, provenanceNodeIdToArmId);

        if (affectedArmIds.Count == 0)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.SymptomResourceAlignment,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                "Correlated findings exist but affected runtime ARM ids are unavailable.",
                []);
        }

        bool anyMisaligned = false;

        foreach (string findingId in candidate.CorrelatedFindingIds)
        {
            if (!findingsById.TryGetValue(findingId, out Finding? finding))
            {
                continue;
            }

            HashSet<string> findingArmIds = ResolveFindingReferencedArmIds(
                finding,
                context.GraphSnapshot,
                searchableArmIds);

            if (findingArmIds.Count == 0)
            {
                continue;
            }

            if (findingArmIds.Any(armId => !affectedArmIds.Contains(armId)))
            {
                anyMisaligned = true;

                break;
            }
        }

        if (anyMisaligned)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.SymptomResourceAlignment,
                SystemicRootCauseCausalVerificationStatus.Refuted,
                "At least one correlated finding binds to a runtime resource outside the shared-module deployment set.",
                []);
        }

        return BuildMarker(
            candidate.CandidateId,
            SystemicRootCauseCausalPropertyKeys.SymptomResourceAlignment,
            SystemicRootCauseCausalVerificationStatus.Verified,
            "Correlated findings overlap only affected runtime ARM ids.",
            []);
    }

    private static SystemicRootCauseCausalVerificationMarker EvaluateModuleVersionPresence(
        SystemicRootCauseCandidate candidate,
        DeploymentConfigurationProvenanceGraph graph)
    {
        ArchitectureLinkageEdge? configuredBy = graph.Edges.FirstOrDefault(edge =>
            string.Equals(
                edge.Type,
                ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ConfiguredBy,
                StringComparison.Ordinal)
            && string.Equals(edge.FromNodeId, candidate.SharedModuleNodeId, StringComparison.Ordinal));

        if (configuredBy is null)
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.ModuleVersionPresent,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                "No configuredBy edge for the shared module instance.",
                []);
        }

        if (!configuredBy.Metadata.TryGetValue("moduleVersion", out string? version)
            || string.IsNullOrWhiteSpace(version))
        {
            return BuildMarker(
                candidate.CandidateId,
                SystemicRootCauseCausalPropertyKeys.ModuleVersionPresent,
                SystemicRootCauseCausalVerificationStatus.Inconclusive,
                "Module source is present but module version metadata is absent.",
                [configuredBy.Id]);
        }

        return BuildMarker(
            candidate.CandidateId,
            SystemicRootCauseCausalPropertyKeys.ModuleVersionPresent,
            SystemicRootCauseCausalVerificationStatus.Verified,
            $"Pinned module version '{version.Trim()}' is recorded on configuredBy evidence.",
            [configuredBy.Id]);
    }

    private static string RollupAttributionStatus(
        SystemicRootCauseCandidate candidate,
        IReadOnlyList<SystemicRootCauseCausalVerificationMarker> markers)
    {
        if (markers.Any(static m =>
                string.Equals(m.Status, SystemicRootCauseCausalVerificationStatus.Refuted, StringComparison.Ordinal)))
        {
            return SystemicRootCauseAttributionStatus.Refuted;
        }

        bool coreVerified = markers
            .Where(static m => m.PropertyKey is SystemicRootCauseCausalPropertyKeys.ModuleAddressUniformity
                or SystemicRootCauseCausalPropertyKeys.RuntimeObservationCoverage
                or SystemicRootCauseCausalPropertyKeys.SymptomResourceAlignment)
            .All(static m => string.Equals(m.Status, SystemicRootCauseCausalVerificationStatus.Verified, StringComparison.Ordinal));

        bool multiSymptomEvidence = candidate.CorrelatedFindingIds.Count >= 2
            || (candidate.CorrelatedFindingIds.Count >= 1 && candidate.CorrelatedCutPointIds.Count >= 1);

        bool blockingGaps = candidate.AttributionGaps.Any(static g =>
            string.Equals(g, "deployment_provenance_gaps_present", StringComparison.Ordinal)
            || string.Equals(g, "runtime_observation_absent", StringComparison.Ordinal));

        if (coreVerified && multiSymptomEvidence && !blockingGaps)
        {
            return SystemicRootCauseAttributionStatus.Confirmed;
        }

        if (!multiSymptomEvidence
            || blockingGaps
            || markers.Any(static m =>
                string.Equals(m.Status, SystemicRootCauseCausalVerificationStatus.Inconclusive, StringComparison.Ordinal)))
        {
            return SystemicRootCauseAttributionStatus.Inconclusive;
        }

        return SystemicRootCauseAttributionStatus.Candidate;
    }

    private static List<string> CorrelateCutPoints(
        SystemicRootCauseCandidate candidate,
        IReadOnlyList<SecurityEvidenceCutPointRecord> cutPoints)
    {
        if (cutPoints.Count == 0 || candidate.CorrelatedAttackPathIds.Count == 0)
        {
            return [];
        }

        HashSet<string> correlatedPathIds = candidate.CorrelatedAttackPathIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<string> cutPointIds = [];

        foreach (SecurityEvidenceCutPointRecord cutPoint in cutPoints)
        {
            IReadOnlyCollection<Guid> collapsedPathIds = ParseCollapsedPathIds(cutPoint.CollapsedPathIdsJson);

            foreach (Guid pathId in collapsedPathIds)
            {
                if (correlatedPathIds.Contains(pathId.ToString("D")))
                {
                    cutPointIds.Add(cutPoint.CutPointId.ToString("D"));

                    break;
                }
            }
        }

        return cutPointIds.Distinct(StringComparer.Ordinal).ToList();
    }

    private static IReadOnlyCollection<Guid> ParseCollapsedPathIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(json)?
                .Where(static id => id != Guid.Empty)
                .Distinct()
                .ToArray() ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static HashSet<string> ResolveFindingReferencedArmIds(
        Finding finding,
        GraphSnapshot? graphSnapshot,
        IEnumerable<string> searchableArmIds)
    {
        HashSet<string> findingArmIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (string armId in searchableArmIds.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(armId))
            {
                continue;
            }

            HashSet<string> relatedNodeIds = BuildRelatedGraphNodeIds(graphSnapshot, armId);

            if (relatedNodeIds.Count > 0
                && finding.RelatedNodeIds.Any(nodeId => relatedNodeIds.Contains(nodeId)))
            {
                findingArmIds.Add(armId);

                continue;
            }

            if (ContainsResourceId(finding.Title, armId)
                || ContainsResourceId(finding.Rationale, armId)
                || finding.Properties.Values.Any(value => ContainsResourceId(value, armId)))
            {
                findingArmIds.Add(armId);
            }
        }

        return findingArmIds;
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

    private static HashSet<string> BuildSearchableArmIds(
        IReadOnlyList<DeploymentConfigurationProvenanceGraph> graphs,
        GraphSnapshot? graphSnapshot)
    {
        HashSet<string> armIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (string armId in BuildProvenanceObservedArmIndex(graphs).Values)
        {
            if (!string.IsNullOrWhiteSpace(armId))
            {
                armIds.Add(armId);
            }
        }

        if (graphSnapshot is not null)
        {
            foreach (GraphNode node in graphSnapshot.Nodes)
            {
                if (!string.IsNullOrWhiteSpace(node.SourceId))
                {
                    armIds.Add(node.SourceId.Trim());
                }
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

    private static HashSet<string> BuildRelatedGraphNodeIds(GraphSnapshot? graphSnapshot, string externalResourceId)
    {
        HashSet<string> nodeIds = new(StringComparer.OrdinalIgnoreCase);

        if (graphSnapshot is null || string.IsNullOrWhiteSpace(externalResourceId))
        {
            return nodeIds;
        }

        foreach (GraphNode node in graphSnapshot.Nodes)
        {
            if (string.Equals(node.SourceId, externalResourceId, StringComparison.OrdinalIgnoreCase))
            {
                nodeIds.Add(node.NodeId);
            }
        }

        return nodeIds;
    }

    private static bool ContainsResourceId(string? text, string resourceId)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(resourceId))
        {
            return false;
        }

        return text.Contains(resourceId, StringComparison.OrdinalIgnoreCase);
    }

    private static SystemicRootCauseCausalVerificationMarker BuildMarker(
        string candidateId,
        string propertyKey,
        string status,
        string rationale,
        IReadOnlyList<string> evidenceEdgeIds) =>
        new()
        {
            MarkerId = BuildMarkerId(candidateId, propertyKey),
            PropertyKey = propertyKey,
            Status = status,
            Rationale = rationale,
            EvidenceEdgeIds = evidenceEdgeIds.ToList(),
        };

    private static string BuildMarkerId(string candidateId, string propertyKey)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{candidateId}|{propertyKey}"));

        return Convert.ToHexStringLower(hash);
    }

    private static void AddAttributionGap(SystemicRootCauseCandidate candidate, string gap)
    {
        if (!candidate.AttributionGaps.Contains(gap, StringComparer.Ordinal))
        {
            candidate.AttributionGaps.Add(gap);
        }
    }
}