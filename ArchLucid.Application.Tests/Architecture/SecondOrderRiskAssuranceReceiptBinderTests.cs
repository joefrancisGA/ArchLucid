using ArchLucid.Application.Architecture;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SecondOrderRiskAssuranceReceiptBinderTests
{
    [Fact]
    public void BindGraphOutputs_attaches_failure_domain_and_concentration_candidates()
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
        SecondOrderRiskAssuranceReceiptResponse receipt = new();

        SecondOrderRiskAssuranceReceiptBinder.BindGraphOutputs(
            graph,
            snapshotId,
            projectScope,
            "primary",
            "standby",
            includeConcentrationPreview: true,
            receipt);

        receipt.FailureDomainCandidates.Should().ContainSingle();
        receipt.FailureDomainCandidates[0].Advisory.Verdict.Should().Be("shared");
        receipt.ConcentrationGraphPreview.Should().NotBeNull();
        receipt.ConcentrationGraphPreview!.Preview.Should().NotBeNull();
        receipt.ConcentrationGraphPreview.Preview!.Cases.Should().NotBeEmpty();
    }
}