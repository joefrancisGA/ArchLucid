using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AttackerSecurityStateTransitionInventoryConditionResolverTests
{
    [Fact]
    public void Inventory_observed_fact_data_plane_hop_maps_condition_met()
    {
        SecurityEvidencePathHopRecord hop = new()
        {
            HopRowId = Guid.NewGuid(),
            PathId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            HopOrdinal = 1,
            FromNodeId = "principal:sp",
            ToNodeId = "resource:sa",
            EdgeType = GraphEdgeTypes.CanRead,
            ProvenanceKind = ProvenanceKind.ObservedFact,
            HopConfidenceBand = PathConfidenceBand.Confirmed,
            InferenceSource = GraphEdgeInferenceSources.InventoryRbacDataPlaneMap,
            EvidenceReference = "inventory:rbac:data-plane",
        };

        string condition = AttackerSecurityStateTransitionInventoryConditionResolver.ResolveConditionKind(
            hop,
            principal: "workload-mi",
            nextPrincipal: "workload-mi");

        condition.Should().Be(AttackerSecurityStateConditionKind.Met);
    }

    [Fact]
    public void Unknown_role_actions_maps_unknown_condition()
    {
        SecurityEvidencePathHopRecord hop = new()
        {
            HopRowId = Guid.NewGuid(),
            PathId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            HopOrdinal = 2,
            FromNodeId = "a",
            ToNodeId = "b",
            EdgeType = "unknown-role-actions",
            ProvenanceKind = ProvenanceKind.ObservedFact,
            HopConfidenceBand = PathConfidenceBand.Confirmed,
            InferenceSource = GraphEdgeInferenceSources.InventoryRbacAssignment,
            EvidenceReference = "inventory:role:unmapped",
        };

        string condition = AttackerSecurityStateTransitionInventoryConditionResolver.ResolveConditionKind(
            hop,
            principal: "Reader",
            nextPrincipal: "Reader");

        condition.Should().Be(AttackerSecurityStateConditionKind.Unknown);
    }

    [Fact]
    public void Inventory_derived_fact_without_inference_source_still_maps_met_for_rbac_edge_type()
    {
        SecurityEvidencePathHopRecord hop = new()
        {
            HopRowId = Guid.NewGuid(),
            PathId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            HopOrdinal = 1,
            FromNodeId = "a",
            ToNodeId = "b",
            EdgeType = GraphEdgeTypes.HasRole,
            ProvenanceKind = ProvenanceKind.DerivedFact,
            HopConfidenceBand = PathConfidenceBand.Probable,
            EvidenceReference = "inventory:role",
        };

        string condition = AttackerSecurityStateTransitionInventoryConditionResolver.ResolveConditionKind(
            hop,
            principal: "Contributor",
            nextPrincipal: "Contributor");

        condition.Should().Be(AttackerSecurityStateConditionKind.Met);
    }
}