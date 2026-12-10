using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class Fnd145SystemicPipelineProductReceiptTests
{
    [Fact]
    public async Task Product_receipt_runs_fnd141_through_fnd144_pipeline()
    {
        DeploymentConfigurationProvenanceGraph graph = SystemicRootCauseCausalVerifierTests.BuildGraphWithResources(
            "1.2.3",
            ("tf:a", "module.shared", ArmA, "arm:a"),
            ("tf:b", "module.shared", ArmB, "arm:b"));

        graph.Nodes.Single(node => node.Id == "arm:a").Metadata["fourRealityDrift"] = "false";
        graph.Nodes.Single(node => node.Id == "arm:b").Metadata["fourRealityDrift"] = "false";

        List<SystemicRootCauseCandidate> candidates =
            DeploymentProvenanceSystemicRootCauseAnalyzer.IdentifyCandidates([graph]).ToList();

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
            BuildFinding("f1", "topology-a"),
            BuildFinding("f2", "topology-b"),
        ];

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            candidate.CorrelatedFindingIds = ["f1", "f2"];
        }

        SystemicRootCauseCausalVerifier.ApplyVerification(candidates, [graph], new SystemicRootCauseCausalVerifier.VerificationContext
        {
            GraphSnapshot = topology,
            Findings = findings,
        });

        SystemicRootCauseRemediationAdvisoryService advisoryService = new(
            new StubCandidateQuery(candidates),
            new NullSystemicRootCauseRemediationPortfolioBindingSource(),
            Mock.Of<IRunRepository>(),
            Mock.Of<IOperationalSecurityFindingRepository>(),
            Mock.Of<IRemediationPatternMatchRepository>(),
            Mock.Of<IScopeContextProvider>(),
            new NullSystemicRemediationReviewedCaptureSpoolSource());

        SystemicRootCauseRemediationAdvisoryResponse? advisory =
            await advisoryService.TryGetByRunIdAsync("receipt-run");

        SystemicRootCauseDurableRemediationResponse durable = DeploymentProvenanceDurableRemediationEvaluator.Evaluate(
            new DeploymentConfigurationProvenanceResponse { Graphs = [graph] },
            candidates);

        candidates.Should().ContainSingle();
        candidates[0].AttributionStatus.Should().Be(SystemicRootCauseAttributionStatus.Confirmed);
        advisory!.LayerOptions.Should().NotBeEmpty();
        durable.AllInstancesVerified.Should().BeTrue();
    }

    private const string ArmA =
        "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/a";

    private const string ArmB =
        "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/b";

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

    private sealed class StubCandidateQuery(IReadOnlyList<SystemicRootCauseCandidate> candidates)
        : ISystemicRootCauseCandidateQueryService
    {
        public Task<SystemicRootCauseCandidateResponse?> TryGetByRunIdAsync(
            string runId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<SystemicRootCauseCandidateResponse?>(new SystemicRootCauseCandidateResponse
            {
                Candidates = candidates.ToList(),
            });
    }
}