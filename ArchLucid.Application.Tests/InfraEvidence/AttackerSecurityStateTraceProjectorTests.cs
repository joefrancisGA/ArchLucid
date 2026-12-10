using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AttackerSecurityStateTraceProjectorTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(
        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"));

    [Fact]
    public void Project_non_confirmed_path_confidence_emits_incomplete_local_view_gap()
    {
        Guid pathId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        SecurityEvidencePathRecord path = BuildPath(pathId, PathConfidenceBand.Probable);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "start", to: "done", edgeType: "privilege",
                evidenceReference: "arm:role-definition:Reader", band: PathConfidenceBand.Confirmed),
        ];

        AttackerSecurityStateTraceResponse response =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        response.TraceGaps.Should().Contain(AttackerSecurityStateTraceGapCodes.IncompleteLocalView);
        response.Transitions.Should().HaveCount(1);
    }

    [Fact]
    public void Project_empty_hops_emits_trace_gap_without_authorizing_execution()
    {
        Guid pathId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        AttackerSecurityStateTraceResponse response =
            AttackerSecurityStateTraceProjector.Project(path, [], Scope);

        response.AuthorizesExecution.Should().BeFalse();
        response.TraceGaps.Should().Contain("path_has_no_hops");
        response.InitialState.Should().BeNull();
        response.Transitions.Should().BeEmpty();
        response.ContractVersion.Should().Be(AttackerSecurityStateContractVersion.Current);
    }

    [Fact]
    public void Project_role_evidence_extracts_principal_without_identity_union()
    {
        Guid pathId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "start", to: "station", edgeType: "role-assignment",
                evidenceReference: "arm:role-definition:Contributor", band: PathConfidenceBand.Confirmed),
            BuildHop(pathId, hopOrdinal: 2, from: "station", to: "done", edgeType: "privilege",
                evidenceReference: "inventory:hop-only", band: PathConfidenceBand.Confirmed),
        ];

        AttackerSecurityStateTraceResponse response =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        response.AuthorizesExecution.Should().BeFalse();
        response.InitialState!.PrincipalId.Should().Be("Contributor");
        response.Transitions.Should().HaveCount(2);
        response.Transitions[0].PrincipalId.Should().Be("Contributor");
        response.Transitions[0].NextPrincipalId.Should().Be("Contributor");
        response.Transitions[1].PrincipalId.Should().Be("unresolved");
        response.Transitions[1].ProjectionGaps.Should().Contain("identity_change_without_role_evidence");
        response.Transitions[1].ConditionKind.Should().Be(AttackerSecurityStateConditionKind.Unknown);
    }

    [Fact]
    public void Project_inventory_rbac_data_plane_hop_maps_met_condition_when_principals_resolve()
    {
        Guid pathId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "principal:sp", to: "resource:sa", edgeType: GraphEdgeTypes.CanRead,
                evidenceReference: "arm:role-definition:Storage%20Blob%20Data%20Reader", band: PathConfidenceBand.Confirmed,
                provenance: ProvenanceKind.ObservedFact,
                inferenceSource: GraphEdgeInferenceSources.InventoryRbacDataPlaneMap),
        ];

        AttackerSecurityStateTraceResponse response =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        response.Transitions.Should().ContainSingle();
        response.Transitions[0].ConditionKind.Should().Be(AttackerSecurityStateConditionKind.Met);
        response.Transitions[0].EvidenceKind.Should().Be(AttackerSecurityStateEvidenceKind.Known);
    }

    [Fact]
    public void Project_unknown_role_actions_hop_maps_unknown_condition_despite_confirmed_band()
    {
        Guid pathId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "a", to: "b", edgeType: "role-assignment",
                evidenceReference: "arm:role-definition:CustomRole", band: PathConfidenceBand.Confirmed),
            BuildHop(pathId, hopOrdinal: 2, from: "b", to: "c", edgeType: "unknown-role-actions",
                evidenceReference: "inventory:role:unmapped", band: PathConfidenceBand.Confirmed,
                inferenceSource: GraphEdgeInferenceSources.InventoryRbacAssignment),
        ];

        AttackerSecurityStateTraceResponse response =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        response.Transitions[1].ConditionKind.Should().Be(AttackerSecurityStateConditionKind.Unknown);
    }

    [Fact]
    public void Project_insufficient_evidence_maps_unknown_condition_and_missing_evidence()
    {
        Guid pathId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "a", to: "b", edgeType: "network",
                evidenceReference: "probe:public-network-access", band: PathConfidenceBand.InsufficientEvidence),
        ];

        AttackerSecurityStateTraceResponse response =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        response.Transitions.Should().ContainSingle();
        AttackerSecurityStateTransition transition = response.Transitions[0];
        transition.EvidenceKind.Should().Be(AttackerSecurityStateEvidenceKind.Missing);
        transition.ConditionKind.Should().Be(AttackerSecurityStateConditionKind.Unknown);
        transition.IndividualHopConfidence.Should().Be(PathConfidenceBand.InsufficientEvidence.ToString());
    }

    [Fact]
    public void Evaluate_after_project_inventory_rbac_hop_chain_is_supported_without_authorizing()
    {
        Guid pathId = Guid.Parse("77777777-7777-7777-7777-777777777777");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "start", to: "station", edgeType: "role-assignment",
                evidenceReference: "arm:role-definition:Storage%20Blob%20Data%20Reader", band: PathConfidenceBand.Confirmed),
            BuildHop(pathId, hopOrdinal: 2, from: "station", to: "resource:sa", edgeType: GraphEdgeTypes.CanRead,
                evidenceReference: "arm:role-definition:Storage%20Blob%20Data%20Reader", band: PathConfidenceBand.Confirmed,
                provenance: ProvenanceKind.ObservedFact,
                inferenceSource: GraphEdgeInferenceSources.InventoryRbacDataPlaneMap),
        ];

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        AttackerSecurityStateTraceEvaluationResponse evaluation =
            AttackerSecurityStateTransitionEvaluator.Evaluate(trace);

        evaluation.AuthorizesExecution.Should().BeFalse();
        evaluation.ChainOutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Supported);
        evaluation.TransitionEvaluations.Should().AllSatisfy(step =>
            step.OutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Supported));
        evaluation.TransitionEvaluations[1].StateBefore!.PrincipalId.Should().Be("Storage Blob Data Reader");
    }

    [Fact]
    public void Feasibility_after_project_inventory_rbac_chain_is_model_supported_at_goal()
    {
        Guid pathId = Guid.Parse("88888888-8888-8888-8888-888888888888");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "start", to: "station", edgeType: "role-assignment",
                evidenceReference: "arm:role-definition:Storage%20Blob%20Data%20Reader", band: PathConfidenceBand.Confirmed),
            BuildHop(pathId, hopOrdinal: 2, from: "station", to: "resource:sa", edgeType: GraphEdgeTypes.CanRead,
                evidenceReference: "arm:role-definition:Storage%20Blob%20Data%20Reader", band: PathConfidenceBand.Confirmed,
                provenance: ProvenanceKind.ObservedFact,
                inferenceSource: GraphEdgeInferenceSources.InventoryRbacDataPlaneMap),
        ];

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        AttackerSecurityStatePathFeasibilityResponse feasibility =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace);

        feasibility.AuthorizesExecution.Should().BeFalse();
        feasibility.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Feasible);
        feasibility.Gate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.ModelSupported);
        feasibility.Witness[^1].NodeId.Should().Be("resource:sa");
    }

    [Fact]
    public void Feasibility_after_unknown_role_actions_hop_is_unknown_without_authorizing()
    {
        Guid pathId = Guid.Parse("99999999-9999-9999-9999-999999999999");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "a", to: "b", edgeType: "role-assignment",
                evidenceReference: "arm:role-definition:CustomRole", band: PathConfidenceBand.Confirmed),
            BuildHop(pathId, hopOrdinal: 2, from: "b", to: "c", edgeType: "unknown-role-actions",
                evidenceReference: "inventory:role:unmapped", band: PathConfidenceBand.Confirmed,
                inferenceSource: GraphEdgeInferenceSources.InventoryRbacAssignment),
        ];

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        AttackerSecurityStatePathFeasibilityResponse feasibility =
            AttackerSecurityStatePathFeasibilityValidator.Validate(trace);

        feasibility.AuthorizesExecution.Should().BeFalse();
        feasibility.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Unknown);
        feasibility.Gate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.Withhold);
    }

    [Fact]
    public void Authority_after_inventory_rbac_chain_allows_model_supported_reporting_only()
    {
        Guid pathId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
        SecurityEvidencePathRecord path = BuildPath(pathId);

        List<SecurityEvidencePathHopRecord> hops =
        [
            BuildHop(pathId, hopOrdinal: 1, from: "start", to: "station", edgeType: "role-assignment",
                evidenceReference: "arm:role-definition:Reader", band: PathConfidenceBand.Confirmed),
            BuildHop(pathId, hopOrdinal: 2, from: "station", to: "resource:vm", edgeType: GraphEdgeTypes.HasRole,
                evidenceReference: "arm:role-definition:Reader", band: PathConfidenceBand.Confirmed,
                provenance: ProvenanceKind.DerivedFact,
                inferenceSource: GraphEdgeInferenceSources.InventoryRbacAssignment),
        ];

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceProjector.Project(path, hops, Scope);

        AttackerSecurityStateBoundedReachabilityResponse reachability =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(trace, maxExpansions: 8);

        AttackerSecurityStatePathAuthorityResponse authority =
            AttackerSecurityStatePathAuthorityGateEvaluator.Map(reachability);

        authority.AuthorizesExecution.Should().BeFalse();
        authority.ReportingGate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.ModelSupported);
        authority.SuppressAuthoritativeExposureClaims.Should().BeFalse();
        authority.PathFeasibilityStatus.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Feasible);
    }

    private static SecurityEvidencePathRecord BuildPath(
        Guid pathId,
        PathConfidenceBand pathConfidence = PathConfidenceBand.Confirmed) =>
        new()
        {
            PathId = pathId,
            SnapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            PathConfidenceBand = pathConfidence,
        };

    private static SecurityEvidencePathHopRecord BuildHop(
        Guid pathId,
        int hopOrdinal,
        string from,
        string to,
        string edgeType,
        string evidenceReference,
        PathConfidenceBand band,
        ProvenanceKind provenance = ProvenanceKind.ObservedFact,
        string? inferenceSource = null) =>
        new()
        {
            HopRowId = Guid.NewGuid(),
            PathId = pathId,
            TenantId = Scope.TenantId,
            HopOrdinal = hopOrdinal,
            FromNodeId = from,
            ToNodeId = to,
            EdgeType = edgeType,
            EvidenceReference = evidenceReference,
            HopConfidenceBand = band,
            ProvenanceKind = provenance,
            InferenceSource = inferenceSource,
        };
}