using ArchLucid.Application.Architecture;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class ArchitectureRunSecondOrderAssuranceEvaluatorTests
{
    [Fact]
    public void Evaluate_binds_multiple_failure_domain_pairs_and_concentration_gaps()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid snapshotId = Guid.NewGuid();
        OperationalDependencySnapshot stamp = new(OperationalDependencySource.AzureInventory, snapshotId, "v1", DateTime.UtcNow);
        OperationalDependencyNode[] nodes =
        [
            new("primary", "Primary", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new("standby", "Standby", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Standard),
            new("resolver", "Resolver", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard),
            new("service", "Service", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical),
        ];

        OperationalDependencyEdge Edge(string dependent) => new(
            dependent,
            "resolver",
            OperationalDependencyKind.DnsConfiguration,
            new(OperationalDependencyRequirement.Required),
            new(stamp, $"dns-{dependent}", "requires-resolver", ProvenanceKind.ObservedFact, null));

        OperationalDependencyGraph graph = new(scope, stamp, nodes, [Edge("primary"), Edge("standby"), Edge("service")]);
        ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        List<FailureDomainNodePair> pairs =
        [
            new() { PrimaryNodeId = "primary", StandbyNodeId = "standby" },
        ];

        ArchitectureRunSecondOrderAssuranceEvaluator.Evaluation evaluation =
            ArchitectureRunSecondOrderAssuranceEvaluator.Evaluate(
                graph,
                snapshotId,
                projectScope,
                pairs,
                includeRecordedConcentrationPreview: true,
                []);

        evaluation.FailureDomainCandidates.Should().ContainSingle();
        evaluation.FailureDomainCandidates[0].Advisory.Verdict.Should().Be("shared");
        evaluation.SecondOrderAdvisoryGaps.Should().Contain(gap => gap.StartsWith("shared_failure_domain:", StringComparison.Ordinal));
        evaluation.ConcentrationGraphPreview.Should().NotBeNull();
        evaluation.ConcentrationGraphPreview!.Preview.Should().NotBeNull();
    }
}