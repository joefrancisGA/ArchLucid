using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-144 read-only milestone projection from FND-141 graphs and FND-142 affected instances.</summary>
public static class DeploymentProvenanceDurableRemediationEvaluator
{
    public static SystemicRootCauseDurableRemediationResponse Evaluate(
        DeploymentConfigurationProvenanceResponse provenance,
        IReadOnlyList<SystemicRootCauseCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(provenance);
        ArgumentNullException.ThrowIfNull(candidates);

        if (candidates.Count == 0 || provenance.Graphs.Count == 0)
        {
            return new SystemicRootCauseDurableRemediationResponse
            {
                ContextSnapshotId = provenance.ContextSnapshotId,
                AuthorizesExecution = false,
            };
        }

        Dictionary<string, DeploymentConfigurationProvenanceGraph> graphsByDeclaration = provenance.Graphs
            .ToDictionary(static graph => graph.DeclarationId, static graph => graph, StringComparer.Ordinal);

        List<SystemicDurableRemediationInstanceProgress> instances = [];

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            if (!graphsByDeclaration.TryGetValue(candidate.SourceDeclarationId, out DeploymentConfigurationProvenanceGraph? graph))
            {
                continue;
            }

            bool sharedSourceCorrected = ModuleSourceHasPinnedVersion(graph, candidate.SharedModuleNodeId);

            foreach (string observedNodeId in candidate.AffectedObservedRuntimeNodeIds)
            {
                instances.Add(EvaluateInstance(graph, candidate, observedNodeId, sharedSourceCorrected));
            }
        }

        instances = instances
            .GroupBy(static row => row.ObservedRuntimeNodeId, StringComparer.Ordinal)
            .Select(static group => group.OrderByDescending(static row => Rank(row.MilestoneStatus)).First())
            .OrderBy(static row => row.ObservedRuntimeNodeId, StringComparer.Ordinal)
            .ToList();

        bool allVerified = instances.Count > 0
            && instances.All(static row =>
                string.Equals(row.MilestoneStatus, SystemicDurableRemediationMilestoneStatus.Verified, StringComparison.Ordinal));

        return new SystemicRootCauseDurableRemediationResponse
        {
            ContextSnapshotId = provenance.ContextSnapshotId,
            Instances = instances,
            AllInstancesVerified = allVerified,
            AuthorizesExecution = false,
        };
    }

    private static int Rank(string status) => status switch
    {
        SystemicDurableRemediationMilestoneStatus.Verified => 4,
        SystemicDurableRemediationMilestoneStatus.Deployed => 3,
        SystemicDurableRemediationMilestoneStatus.SourceCorrected => 2,
        _ => 1,
    };

    private static SystemicDurableRemediationInstanceProgress EvaluateInstance(
        DeploymentConfigurationProvenanceGraph graph,
        SystemicRootCauseCandidate candidate,
        string observedNodeId,
        bool sharedSourceCorrected)
    {
        Dictionary<string, ArchitectureLinkageNode> nodes = graph.Nodes
            .ToDictionary(static node => node.Id, static node => node, StringComparer.Ordinal);

        if (!nodes.TryGetValue(observedNodeId, out ArchitectureLinkageNode? observed))
        {
            return new SystemicDurableRemediationInstanceProgress
            {
                ObservedRuntimeNodeId = observedNodeId,
                MilestoneStatus = SystemicDurableRemediationMilestoneStatus.Unknown,
                MilestoneGaps = ["observed_runtime_node_absent"],
            };
        }

        string? terraformNodeId = graph.Edges
            .FirstOrDefault(edge =>
                string.Equals(edge.Type, ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ObservedFrom, StringComparison.Ordinal)
                && string.Equals(edge.FromNodeId, observedNodeId, StringComparison.Ordinal))
            ?.ToNodeId;

        List<string> gaps = [];

        if (!sharedSourceCorrected)
        {
            gaps.Add("shared_module_source_version_unpinned");
        }

        if (string.IsNullOrWhiteSpace(terraformNodeId) || !nodes.ContainsKey(terraformNodeId))
        {
            gaps.Add("terraform_resource_link_absent");

            return new SystemicDurableRemediationInstanceProgress
            {
                ObservedRuntimeNodeId = observedNodeId,
                CloudResourceArmId = observed.ReferenceId,
                MilestoneStatus = sharedSourceCorrected
                    ? SystemicDurableRemediationMilestoneStatus.SourceCorrected
                    : SystemicDurableRemediationMilestoneStatus.Unknown,
                MilestoneGaps = gaps,
            };
        }

        bool deployed = candidate.AffectedTerraformResourceNodeIds.Contains(terraformNodeId, StringComparer.Ordinal);

        if (!deployed)
        {
            gaps.Add("instance_not_in_systemic_candidate_scope");
        }

        if (graph.LineageGaps.Count > 0)
        {
            gaps.Add("deployment_provenance_gaps_present");
        }

        bool drift = observed.Metadata.TryGetValue("fourRealityDrift", out string? driftValue)
            && string.Equals(driftValue, "true", StringComparison.OrdinalIgnoreCase);

        if (drift)
        {
            gaps.Add("four_reality_drift_observed");
        }

        string milestone = SystemicDurableRemediationMilestoneStatus.Unknown;

        if (sharedSourceCorrected && deployed)
        {
            milestone = SystemicDurableRemediationMilestoneStatus.Deployed;
        }
        else if (sharedSourceCorrected)
        {
            milestone = SystemicDurableRemediationMilestoneStatus.SourceCorrected;
        }

        if (sharedSourceCorrected && deployed && !drift && gaps.Count == 0)
        {
            milestone = SystemicDurableRemediationMilestoneStatus.Verified;
        }

        return new SystemicDurableRemediationInstanceProgress
        {
            ObservedRuntimeNodeId = observedNodeId,
            CloudResourceArmId = observed.ReferenceId,
            MilestoneStatus = milestone,
            MilestoneGaps = gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
        };
    }

    private static bool ModuleSourceHasPinnedVersion(DeploymentConfigurationProvenanceGraph graph, string moduleNodeId)
    {
        ArchitectureLinkageEdge? configuredBy = graph.Edges.FirstOrDefault(edge =>
            string.Equals(edge.Type, ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ConfiguredBy, StringComparison.Ordinal)
            && string.Equals(edge.FromNodeId, moduleNodeId, StringComparison.Ordinal));

        return configuredBy is not null
            && configuredBy.Metadata.TryGetValue("moduleVersion", out string? version)
            && !string.IsNullOrWhiteSpace(version);
    }
}