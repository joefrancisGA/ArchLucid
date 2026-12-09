using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRootCauseCausalVerifierTests
{
    private const string ArmA =
        "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/a";

    private const string ArmB =
        "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/b";

    [Fact]
    public void ApplyVerification_confirms_when_core_markers_verify_and_two_findings_align()
    {
        DeploymentConfigurationProvenanceGraph graph = BuildGraphWithResources(
            configuredByVersion: "1.2.3",
            ("tf:a", "module.shared", ArmA, "arm:a"),
            ("tf:b", "module.shared", ArmB, "arm:b"));

        SystemicRootCauseCandidate candidate = BuildCandidate(graph, ["tf:a", "tf:b"], ["arm:a", "arm:b"], ["f1", "f2"]);
        GraphSnapshot topology = BuildTopology([("topology-a", ArmA), ("topology-b", ArmB)]);

        List<Finding> findings =
        [
            BuildFinding("f1", "topology-a"),
            BuildFinding("f2", "topology-b"),
        ];

        RunVerifier([candidate], graph, topology, findings, []);

        candidate.AttributionStatus.Should().Be(SystemicRootCauseAttributionStatus.Confirmed);
    }

    [Fact]
    public void ApplyVerification_refutes_when_correlated_finding_binds_outside_affected_runtime()
    {
        DeploymentConfigurationProvenanceGraph graph = BuildGraphWithResources(
            configuredByVersion: null,
            ("tf:a", "module.shared", ArmA, "arm:a"));

        SystemicRootCauseCandidate candidate = BuildCandidate(graph, ["tf:a"], ["arm:a"], ["f-outside"]);
        GraphSnapshot topology = BuildTopology([("topology-a", ArmA), ("topology-other", ArmB)]);

        List<Finding> findings = [BuildFinding("f-outside", "topology-other")];

        RunVerifier([candidate], graph, topology, findings, []);

        candidate.AttributionStatus.Should().Be(SystemicRootCauseAttributionStatus.Refuted);
    }

    [Fact]
    public void ApplyVerification_links_cut_points_to_collapsed_attack_paths()
    {
        Guid pathId = Guid.NewGuid();
        Guid cutPointId = Guid.NewGuid();

        DeploymentConfigurationProvenanceGraph graph = BuildGraphWithResources(
            configuredByVersion: null,
            ("tf:a", "module.shared", ArmA, "arm:a"));

        SystemicRootCauseCandidate candidate = BuildCandidate(graph, ["tf:a"], ["arm:a"], ["f1"]);
        candidate.CorrelatedAttackPathIds = [pathId.ToString("D")];

        GraphSnapshot topology = BuildTopology([("topology-a", ArmA)]);

        List<SecurityEvidenceCutPointRecord> cutPoints =
        [
            new()
            {
                CutPointId = cutPointId,
                TenantId = Guid.NewGuid(),
                SnapshotId = Guid.NewGuid(),
                RuleVersion = "v1",
                CutKind = SecurityEvidenceCutPointKind.Edge,
                CutKey = "edge-cut",
                PathsCollapsedCount = 1,
                OperationalCostClass = SecurityEvidenceCutPointOperationalCostClass.NetworkNsG,
                LeverageScore = 1m,
                CutOrder = 1,
                EvidenceReferencesJson = "[]",
                CollapsedPathIdsJson = $"[\"{pathId:D}\"]",
            },
        ];

        RunVerifier([candidate], graph, topology, [BuildFinding("f1", "topology-a")], cutPoints);

        candidate.CorrelatedCutPointIds.Should().ContainSingle(cutPointId.ToString("D"));
    }

    private static void RunVerifier(
        List<SystemicRootCauseCandidate> candidates,
        DeploymentConfigurationProvenanceGraph graph,
        GraphSnapshot topology,
        IReadOnlyList<Finding> findings,
        IReadOnlyList<SecurityEvidenceCutPointRecord> cutPoints)
    {
        SystemicRootCauseCausalVerifier.VerificationContext context = new()
        {
            GraphSnapshot = topology,
            Findings = findings,
            CutPoints = cutPoints,
        };

        SystemicRootCauseCausalVerifier.ApplyVerification(candidates, [graph], context);
    }

    private static SystemicRootCauseCandidate BuildCandidate(
        DeploymentConfigurationProvenanceGraph graph,
        IReadOnlyList<string> terraformNodeIds,
        IReadOnlyList<string> observedNodeIds,
        IReadOnlyList<string> correlatedFindingIds) =>
        new()
        {
            CandidateId = "cand-test",
            AttributionStatus = SystemicRootCauseAttributionStatus.Candidate,
            SharedCauseKind = DeploymentProvenanceSystemicRootCauseAnalyzer.SharedCauseKindTerraformModuleInstance,
            SourceDeclarationId = graph.DeclarationId,
            SharedModuleNodeId = "module:shared",
            SharedModuleReferenceId = "module.shared",
            AffectedTerraformResourceNodeIds = terraformNodeIds.ToList(),
            AffectedObservedRuntimeNodeIds = observedNodeIds.ToList(),
            EvidenceEdgeIds = graph.Edges.Select(static e => e.Id).ToList(),
            CorrelatedFindingIds = correlatedFindingIds.ToList(),
        };

    internal static DeploymentConfigurationProvenanceGraph BuildGraphWithResources(
        string? configuredByVersion,
        params (string TfNodeId, string ModuleAddress, string ArmId, string ObservedNodeId)[] resources)
    {
        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-1",
            SourceFormat = "terraform-show-json",
        };

        graph.Nodes.Add(new ArchitectureLinkageNode
        {
            Id = "module:shared",
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformModuleInstance,
            ReferenceId = "module.shared",
            Name = "module.shared",
        });

        graph.Nodes.Add(new ArchitectureLinkageNode
        {
            Id = "decl:decl-1",
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.InfrastructureDeclaration,
            ReferenceId = "decl-1",
            Name = "decl-1",
        });

        ArchitectureLinkageEdge configuredBy = new()
        {
            Id = "edge:configuredBy",
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ConfiguredBy,
            FromNodeId = "module:shared",
            ToNodeId = "decl:decl-1",
        };

        configuredBy.Metadata["moduleSource"] = "git::https://example/module";

        if (!string.IsNullOrWhiteSpace(configuredByVersion))
        {
            configuredBy.Metadata["moduleVersion"] = configuredByVersion;
        }

        graph.Edges.Add(configuredBy);

        foreach ((string tfNodeId, string moduleAddress, string armId, string observedNodeId) in resources)
        {
            graph.Nodes.Add(new ArchitectureLinkageNode
            {
                Id = tfNodeId,
                Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformResource,
                ReferenceId = tfNodeId,
                Name = tfNodeId,
                Metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["moduleAddress"] = moduleAddress,
                },
            });

            graph.Nodes.Add(new ArchitectureLinkageNode
            {
                Id = observedNodeId,
                Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                ReferenceId = armId,
                Name = armId,
            });

            graph.Edges.Add(new ArchitectureLinkageEdge
            {
                Id = $"edge:deployed:{tfNodeId}",
                Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.DeployedBy,
                FromNodeId = tfNodeId,
                ToNodeId = "module:shared",
            });

            graph.Edges.Add(new ArchitectureLinkageEdge
            {
                Id = $"edge:observed:{observedNodeId}",
                Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ObservedFrom,
                FromNodeId = observedNodeId,
                ToNodeId = tfNodeId,
            });
        }

        return graph;
    }

    private static GraphSnapshot BuildTopology(IReadOnlyList<(string NodeId, string ArmId)> nodes) =>
        new()
        {
            GraphSnapshotId = Guid.NewGuid(),
            Nodes = nodes.Select(pair => new GraphNode
            {
                NodeId = pair.NodeId,
                SourceId = pair.ArmId,
                Label = pair.NodeId,
            }).ToList(),
        };

    private static Finding BuildFinding(string id, string relatedNodeId) =>
        new()
        {
            FindingId = id,
            FindingType = "Policy",
            Category = "Network",
            Severity = FindingSeverity.Warning,
            Title = "Subnet exposure",
            Rationale = "Review subnet controls.",
            RelatedNodeIds = [relatedNodeId],
        };
}