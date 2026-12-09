using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRootCauseFindingCorrelatorTests
{
    [Fact]
    public void ApplyCorrelations_links_findings_and_attack_paths_by_resource_overlap()
    {
        const string armId =
            "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/a";

        SystemicRootCauseCandidate candidate = new()
        {
            CandidateId = "cand-1",
            AttributionStatus = SystemicRootCauseAttributionStatus.Candidate,
            SharedCauseKind = DeploymentProvenanceSystemicRootCauseAnalyzer.SharedCauseKindTerraformModuleInstance,
            SourceDeclarationId = "decl-1",
            SharedModuleNodeId = "module:module.shared",
            SharedModuleReferenceId = "module.shared",
            AffectedObservedRuntimeNodeIds = ["arm:observed-a"],
        };

        DeploymentConfigurationProvenanceGraph provenance = new()
        {
            DeclarationId = "decl-1",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = "arm:observed-a",
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                    ReferenceId = armId,
                    Name = "a",
                },
            ],
        };

        GraphSnapshot graph = new()
        {
            GraphSnapshotId = Guid.NewGuid(),
            Nodes =
            [
                new GraphNode
                {
                    NodeId = "topology-a",
                    Label = "subnet a",
                    SourceId = armId,
                },
            ],
        };

        List<Finding> findings =
        [
            new()
            {
                FindingId = "finding-1",
                FindingType = "Policy",
                Category = "Network",
                Severity = FindingSeverity.Warning,
                Title = "Subnet exposure",
                Rationale = "Review subnet controls.",
                RelatedNodeIds = ["topology-a"],
            },
        ];

        Guid cloudResourceId = Guid.NewGuid();
        Guid pathId = Guid.NewGuid();

        SystemicRootCauseFindingCorrelator.CorrelationContext context = new()
        {
            GraphSnapshot = graph,
            Findings = findings,
            InventoryResources =
            [
                new AzureInventoryResourceRecord
                {
                    SnapshotId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    CloudResourceId = cloudResourceId,
                    AzureResourceId = armId,
                    ResourceType = "Microsoft.Network/virtualNetworks/subnets",
                },
            ],
            AttackPaths =
            [
                new SecurityEvidencePathWithHops(
                    new SecurityEvidencePathRecord
                    {
                        PathId = pathId,
                        TenantId = Guid.NewGuid(),
                        WorkspaceId = Guid.NewGuid(),
                        ProjectId = Guid.NewGuid(),
                        SnapshotId = Guid.NewGuid(),
                        PathKind = PathKind.Privilege,
                        PathConfidenceBand = PathConfidenceBand.Confirmed,
                        CanonicalHopHashSha256 = [],
                        WeakestHopOrdinal = 1,
                    },
                    [
                        new SecurityEvidencePathHopRecord
                        {
                            HopRowId = Guid.NewGuid(),
                            PathId = pathId,
                            TenantId = Guid.NewGuid(),
                            HopOrdinal = 1,
                            FromNodeId = "a",
                            ToNodeId = "b",
                            EdgeType = "contains",
                            ProvenanceKind = ProvenanceKind.ObservedFact,
                            HopConfidenceBand = PathConfidenceBand.Confirmed,
                            EvidenceReference = "inv",
                            CloudResourceId = cloudResourceId,
                        },
                    ]),
            ],
        };

        List<SystemicRootCauseCandidate> candidates = [candidate];
        SystemicRootCauseFindingCorrelator.ApplyCorrelations(candidates, [provenance], context);

        candidate.CorrelatedFindingIds.Should().ContainSingle("finding-1");
        candidate.CorrelatedAttackPathIds.Should().ContainSingle(pathId.ToString("D"));
        candidate.AttributionGaps.Should().NotContain("finding_correlation_absent");
        candidate.AttributionGaps.Should().NotContain("attack_path_commonality_absent");
    }
}