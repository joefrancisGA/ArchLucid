using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.SecureNowArchitect;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowMaterializerAiInferenceConfidenceTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid PathId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid SnapshotId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public void PrivilegePathMaterializer_ai_inference_never_maps_to_confirmed()
    {
        IReadOnlyList<SecurityEvidencePathHopRecord> hops = PrivilegePathMaterializer.BuildHopRecords(
            TenantId,
            PathId,
            SnapshotId,
            [CreateEdge(GraphEdgeTypes.HasRole, ProvenanceKind.AiInference)]);

        hops.Should().ContainSingle()
            .Which.HopConfidenceBand.Should().Be(PathConfidenceBand.Possible);
    }

    [Fact]
    public void ReachabilityPathMaterializer_ai_inference_never_maps_to_confirmed()
    {
        IReadOnlyList<SecurityEvidencePathHopRecord> hops = ReachabilityPathMaterializer.BuildHopRecords(
            TenantId,
            PathId,
            SnapshotId,
            [CreateEdge(GraphEdgeTypes.CanReach, ProvenanceKind.AiInference)]);

        hops.Should().ContainSingle()
            .Which.HopConfidenceBand.Should().Be(PathConfidenceBand.Possible);
    }

    [Fact]
    public void SharedControlBlastRadiusMaterializer_ai_inference_never_maps_to_confirmed()
    {
        IReadOnlyList<SecurityEvidencePathHopRecord> hops = SharedControlBlastRadiusMaterializer.BuildHopRecords(
            TenantId,
            PathId,
            SnapshotId,
            [CreateEdge(GraphEdgeTypes.AppliesTo, ProvenanceKind.AiInference)]);

        hops.Should().ContainSingle()
            .Which.HopConfidenceBand.Should().Be(PathConfidenceBand.Possible);
    }

    [Fact]
    public void CapabilityToFlowMaterializer_ai_inference_unrestricted_egress_never_maps_to_confirmed()
    {
        IReadOnlyList<SecurityEvidencePathHopRecord> hops = CapabilityToFlowMaterializer.BuildHopRecords(
            TenantId,
            PathId,
            SnapshotId,
            [
                CreateEdge(
                    SecureNowArchitectConstants.UnrestrictedEgressHopEdgeType,
                    ProvenanceKind.AiInference),
            ]);

        hops.Should().ContainSingle()
            .Which.HopConfidenceBand.Should().Be(PathConfidenceBand.Possible);
    }

    private static PrivilegePathEdge CreateEdge(string edgeType, ProvenanceKind provenance) =>
        new()
        {
            FromNodeId = "from-node",
            ToNodeId = "to-node",
            EdgeType = edgeType,
            ProvenanceKind = provenance,
        };
}
