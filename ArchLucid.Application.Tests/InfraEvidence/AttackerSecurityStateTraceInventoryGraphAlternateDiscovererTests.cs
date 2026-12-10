using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AttackerSecurityStateTraceInventoryGraphAlternateDiscovererTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid PathId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid SnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(TenantId, WorkspaceId, ProjectId);

    private const string RgScope = "/subscriptions/sub/resourceGroups/rg";
    private const string StorageSa1 =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
    private const string StorageSa2 =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa2";

    [Fact]
    public void Apply_adds_read_write_sibling_on_same_resource_as_alternate()
    {
        SecurityEvidencePathWithHops witness = BuildWitnessPath(GraphEdgeTypes.CanRead);
        InventoryPrivilegePathGraphSnapshot graph = BuildGraphWithReadWriteSiblings();

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceAssembly.Build(
                witness.Path,
                witness.Hops,
                Scope,
                inventoryPrivilegeGraph: graph);

        trace.AlternateTransitions.Should().HaveCount(1);
        trace.AlternateTransitions[0].TransitionId.Should().StartWith("graph-alt-");
        trace.AlternateTransitions[0].ToNodeId.Should().Be("resource:sa");
        trace.AlternateTransitions[0].FromNodeId.Should().Be("station");
        trace.Transitions.Should().HaveCount(3);
    }

    [Fact]
    public void Apply_adds_control_to_data_read_sibling_on_same_resource_as_alternate()
    {
        SecurityEvidencePathWithHops witness = BuildWitnessPath(GraphEdgeTypes.CanControlCode);
        InventoryPrivilegePathGraphSnapshot graph = new()
        {
            OutgoingEdges = new Dictionary<string, List<PrivilegePathEdge>>(StringComparer.OrdinalIgnoreCase)
            {
                ["station"] =
                [
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = "resource:sa",
                        EdgeType = GraphEdgeTypes.CanControlCode,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                    },
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = "resource:sa",
                        EdgeType = GraphEdgeTypes.CanRead,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                        InferenceSource = GraphEdgeInferenceSources.InventoryControlToDataConversion,
                    },
                ],
            },
        };

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceAssembly.Build(
                witness.Path,
                witness.Hops,
                Scope,
                inventoryPrivilegeGraph: graph);

        trace.AlternateTransitions.Should().HaveCount(1);
        trace.AlternateTransitions[0].ToNodeId.Should().Be("resource:sa");
        trace.AlternateTransitions[0].TransitionId.Should().Contain(GraphEdgeTypes.CanRead);
    }

    [Fact]
    public void Apply_adds_credential_read_sibling_on_same_resource_as_alternate()
    {
        SecurityEvidencePathWithHops witness = BuildWitnessPath(GraphEdgeTypes.CanAddCredential);
        InventoryPrivilegePathGraphSnapshot graph = new()
        {
            OutgoingEdges = new Dictionary<string, List<PrivilegePathEdge>>(StringComparer.OrdinalIgnoreCase)
            {
                ["station"] =
                [
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = "resource:sa",
                        EdgeType = GraphEdgeTypes.CanAddCredential,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                    },
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = "resource:sa",
                        EdgeType = GraphEdgeTypes.CanRead,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                    },
                ],
            },
        };

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceAssembly.Build(
                witness.Path,
                witness.Hops,
                Scope,
                inventoryPrivilegeGraph: graph);

        trace.AlternateTransitions.Should().HaveCount(1);
        trace.AlternateTransitions[0].TransitionId.Should().Contain(GraphEdgeTypes.CanRead);
    }

    [Fact]
    public void Apply_adds_descendant_control_to_data_sibling_storage_as_alternate()
    {
        SecurityEvidencePathWithHops witness = BuildWitnessPathWithRoleScopeAndDataHop(
            RgScope,
            StorageSa1,
            GraphEdgeTypes.CanRead,
            GraphEdgeInferenceSources.InventoryControlToDataConversion);
        InventoryPrivilegePathGraphSnapshot graph = new()
        {
            OutgoingEdges = new Dictionary<string, List<PrivilegePathEdge>>(StringComparer.OrdinalIgnoreCase)
            {
                ["station"] =
                [
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = StorageSa1,
                        EdgeType = GraphEdgeTypes.CanRead,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                        InferenceSource = GraphEdgeInferenceSources.InventoryControlToDataConversion,
                    },
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = StorageSa2,
                        EdgeType = GraphEdgeTypes.CanRead,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                        InferenceSource = GraphEdgeInferenceSources.InventoryControlToDataConversion,
                    },
                ],
            },
        };

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceAssembly.Build(
                witness.Path,
                witness.Hops,
                Scope,
                inventoryPrivilegeGraph: graph);

        trace.AlternateTransitions.Should().HaveCount(1);
        trace.AlternateTransitions[0].ToNodeId.Should().Be(StorageSa2);
    }

    private static InventoryPrivilegePathGraphSnapshot BuildGraphWithReadWriteSiblings() =>
        new()
        {
            OutgoingEdges = new Dictionary<string, List<PrivilegePathEdge>>(StringComparer.OrdinalIgnoreCase)
            {
                ["station"] =
                [
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = "resource:sa",
                        EdgeType = GraphEdgeTypes.CanRead,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                    },
                    new PrivilegePathEdge
                    {
                        FromNodeId = "station",
                        ToNodeId = "resource:sa",
                        EdgeType = GraphEdgeTypes.CanWrite,
                        ProvenanceKind = ProvenanceKind.DerivedFact,
                    },
                ],
            },
        };

    private static SecurityEvidencePathWithHops BuildWitnessPath(string terminalEdgeType) =>
        BuildWitnessPathWithRoleScopeAndDataHop("scope:contributor", "resource:sa", terminalEdgeType, null);

    private static SecurityEvidencePathWithHops BuildWitnessPathWithRoleScopeAndDataHop(
        string roleScopeNodeId,
        string dataTargetNodeId,
        string dataEdgeType,
        string? dataInferenceSource)
    {
        DateTime utcNow = DateTime.UtcNow;
        List<SecurityEvidencePathHopRecord> hops =
        [
            new()
            {
                HopRowId = Guid.NewGuid(),
                PathId = PathId,
                TenantId = TenantId,
                HopOrdinal = 1,
                FromNodeId = "start",
                ToNodeId = "station",
                EdgeType = "role-assignment",
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Contributor",
            },
            new()
            {
                HopRowId = Guid.NewGuid(),
                PathId = PathId,
                TenantId = TenantId,
                HopOrdinal = 2,
                FromNodeId = "station",
                ToNodeId = roleScopeNodeId,
                EdgeType = GraphEdgeTypes.HasRole,
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                EvidenceReference = "arm:role-definition:Contributor",
            },
            new()
            {
                HopRowId = Guid.NewGuid(),
                PathId = PathId,
                TenantId = TenantId,
                HopOrdinal = 3,
                FromNodeId = "station",
                ToNodeId = dataTargetNodeId,
                EdgeType = dataEdgeType,
                ProvenanceKind = ProvenanceKind.DerivedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                InferenceSource = dataInferenceSource ?? GraphEdgeInferenceSources.InventoryRbacDataPlaneMap,
                EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Contributor",
            },
        ];

        SecurityEvidencePathRecord header = new()
        {
            PathId = PathId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            SnapshotId = SnapshotId,
            PathKind = PathKind.Privilege,
            PathConfidenceBand = PathConfidenceBand.Confirmed,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        SecurityEvidencePathGuard.ValidatedPath validated =
            SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

        return new SecurityEvidencePathWithHops(validated.Path, validated.Hops.ToList());
    }
}