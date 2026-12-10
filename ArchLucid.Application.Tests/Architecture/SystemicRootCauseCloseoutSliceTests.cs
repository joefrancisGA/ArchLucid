using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRootCauseCloseoutSliceTests
{
    private const string ArmA =
        "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/a";

    private const string ArmB =
        "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/b";

    [Fact]
    public void ApplyVerification_sets_cut_point_promotion_when_confirmed_with_cut_points()
    {
        Guid pathId = Guid.NewGuid();
        Guid cutPointId = Guid.NewGuid();

        DeploymentConfigurationProvenanceGraph graph = SystemicRootCauseCausalVerifierTests.BuildGraphWithResources(
            "1.0.0",
            ("tf:a", "module.shared", ArmA, "arm:a"),
            ("tf:b", "module.shared", ArmB, "arm:b"));

        SystemicRootCauseCandidate candidate = new()
        {
            CandidateId = "cand",
            SourceDeclarationId = graph.DeclarationId,
            SharedModuleNodeId = "module:shared",
            SharedModuleReferenceId = "module.shared",
            SharedCauseKind = DeploymentProvenanceSystemicRootCauseAnalyzer.SharedCauseKindTerraformModuleInstance,
            AffectedTerraformResourceNodeIds = ["tf:a", "tf:b"],
            AffectedObservedRuntimeNodeIds = ["arm:a", "arm:b"],
            CorrelatedFindingIds = ["f1", "f2"],
            CorrelatedAttackPathIds = [pathId.ToString("D")],
            EvidenceEdgeIds = graph.Edges.Select(static edge => edge.Id).ToList(),
        };

        GraphSnapshot topology = new()
        {
            GraphSnapshotId = Guid.NewGuid(),
            Nodes =
            [
                new GraphNode { NodeId = "topology-a", SourceId = ArmA, Label = "a" },
                new GraphNode { NodeId = "topology-b", SourceId = ArmB, Label = "b" },
            ],
        };

        List<Finding> findings =
        [
            new()
            {
                FindingId = "f1",
                FindingType = "Policy",
                Category = "Network",
                Severity = FindingSeverity.Warning,
                Title = "Gap",
                Rationale = "Gap",
                RelatedNodeIds = ["topology-a"],
            },
            new()
            {
                FindingId = "f2",
                FindingType = "Policy",
                Category = "Network",
                Severity = FindingSeverity.Warning,
                Title = "Gap",
                Rationale = "Gap",
                RelatedNodeIds = ["topology-b"],
            },
        ];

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

        List<SystemicRootCauseCandidate> candidates = [candidate];

        SystemicRootCauseCausalVerifier.ApplyVerification(candidates, [graph], new SystemicRootCauseCausalVerifier.VerificationContext
        {
            GraphSnapshot = topology,
            Findings = findings,
            CutPoints = cutPoints,
        });

        candidate.AttributionStatus.Should().Be(SystemicRootCauseAttributionStatus.Confirmed);
        candidate.CutPointPromotionEligible.Should().BeTrue();
        candidate.HumanReviewOverrideRecommended.Should().BeFalse();
    }

    [Fact]
    public void PortfolioBinder_links_causes_and_actions_by_finding_overlap()
    {
        Guid findingId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            LayerOptions =
            [
                new SystemicRootCauseRemediationLayerOption
                {
                    OptionId = "shared-module:test",
                    Layer = RemediationCausalLayerKind.SharedModule,
                    AffectedFindingIds = [findingId.ToString("D")],
                },
            ],
        };

        PortfolioActionProposal action = new(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "terraformModule",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            [findingId],
            [new PortfolioEvidenceReference(PortfolioEvidenceKind.Finding, findingId, "abc123")]);

        PortfolioCauseProposal cause = new(
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            [findingId],
            PortfolioSupport.Reviewed,
            [new PortfolioEvidenceReference(PortfolioEvidenceKind.Finding, findingId, "def456")]);

        ProjectSnapshotScopeKey scope = ProjectSnapshotScopeKey.Create(
            ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
            Guid.NewGuid());

        RemediationPortfolioProposal proposal = new(
            new PortfolioBinding(scope, "inv-sha", "policy", "engine", "risk"),
            true,
            [action],
            [cause],
            [],
            [],
            []);

        SystemicRootCauseRemediationPortfolioBinder.Apply(advisory, proposal, "reviewed-sha");

        advisory.ReviewedPortfolioProposalSha256.Should().Be("reviewed-sha");
        SystemicRootCauseRemediationLayerOption option = advisory.LayerOptions[0];
        option.LinkedPortfolioCauseKeys.Should().ContainSingle(cause.Key.ToString("D"));
        option.LinkedPortfolioActionKeys.Should().ContainSingle(action.Key.ToString("D"));
        option.PortfolioEvidenceSha256.Should().BeEquivalentTo(["abc123", "def456"]);
    }

    [Fact]
    public void DurableRemediationEvaluator_marks_verified_when_source_deployed_and_no_drift()
    {
        DeploymentConfigurationProvenanceGraph graph = SystemicRootCauseCausalVerifierTests.BuildGraphWithResources(
            "1.0.0",
            ("tf:a", "module.shared", ArmA, "arm:a"));

        graph.Nodes.Single(node => node.Id == "arm:a").Metadata["fourRealityDrift"] = "false";

        SystemicRootCauseCandidate candidate = new()
        {
            CandidateId = "cand",
            SourceDeclarationId = graph.DeclarationId,
            SharedModuleNodeId = "module:shared",
            AffectedTerraformResourceNodeIds = ["tf:a"],
            AffectedObservedRuntimeNodeIds = ["arm:a"],
        };

        SystemicRootCauseDurableRemediationResponse response = DeploymentProvenanceDurableRemediationEvaluator.Evaluate(
            new DeploymentConfigurationProvenanceResponse { Graphs = [graph] },
            [candidate]);

        response.AllInstancesVerified.Should().BeTrue();
        response.Instances.Should().ContainSingle(row =>
            row.MilestoneStatus == SystemicDurableRemediationMilestoneStatus.Verified);
    }

}