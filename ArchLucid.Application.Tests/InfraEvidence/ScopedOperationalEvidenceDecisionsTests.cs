using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ScopedOperationalEvidenceDecisionsTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 1, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Rollout_retains_per_instance_progress_and_rejects_old_generation_and_expired_observations()
    {
        var first = new DurableRemediationCoverage.Target(Guid.NewGuid(), Guid.NewGuid());
        var second = new DurableRemediationCoverage.Target(Guid.NewGuid(), Guid.NewGuid());
        var source = new DurableRemediationCoverage.SourceReceipt(Scope, "corrected-revision", Guid.NewGuid());
        var deployed = new DurableRemediationCoverage.DeploymentReceipt(Scope, first, source.SourceRevision, Guid.NewGuid(), Now.AddMinutes(-5));
        var current = new DurableRemediationCoverage.ObservationReceipt(Scope, first, deployed.DeploymentId,
            Now.AddMinutes(-2), Now.AddMinutes(5), Guid.NewGuid(), true);
        var report = DurableRemediationCoverage.Evaluate(Scope, source, [first, second], [deployed], [current], Now);
        Assert.Equal(DurableRemediationCoverage.Status.Verified, report.Instances[0].Stage);
        Assert.Equal(DurableRemediationCoverage.Status.SourceCorrected, report.Instances[1].Stage);
        Assert.False(report.AllVerified);

        foreach (var stale in new[] { current with { ExpiresUtc = Now }, current with { DeploymentId = Guid.NewGuid() },
                     current with { ObservedUtc = deployed.DeployedUtc.AddTicks(-1) } })
        {
            report = DurableRemediationCoverage.Evaluate(Scope, source, [first], [deployed], [stale], Now);
            Assert.Equal(DurableRemediationCoverage.Status.Deployed, Assert.Single(report.Instances).Stage);
            Assert.False(report.AllVerified);
        }
    }

    [Fact]
    public void Superseding_deployment_blocks_verified_and_records_recurrence_gap()
    {
        var target = new DurableRemediationCoverage.Target(Guid.NewGuid(), Guid.NewGuid());
        var source = new DurableRemediationCoverage.SourceReceipt(Scope, "corrected-revision", Guid.NewGuid());
        var deployed = new DurableRemediationCoverage.DeploymentReceipt(
            Scope,
            target,
            source.SourceRevision,
            Guid.NewGuid(),
            Now.AddMinutes(-5));
        var superseding = new DurableRemediationCoverage.DeploymentReceipt(
            Scope,
            target,
            "regressed-revision",
            Guid.NewGuid(),
            Now.AddMinutes(-1));
        var runtime = new DurableRemediationCoverage.ObservationReceipt(
            Scope,
            target,
            deployed.DeploymentId,
            Now.AddMinutes(-2),
            Now.AddMinutes(5),
            Guid.NewGuid(),
            true);

        DurableRemediationCoverage.Report report = DurableRemediationCoverage.Evaluate(
            Scope,
            source,
            [target],
            [deployed, superseding],
            [runtime],
            Now);

        DurableRemediationCoverage.InstanceProgress row = Assert.Single(report.Instances);
        Assert.Equal(DurableRemediationCoverage.Status.Deployed, row.Stage);
        Assert.Contains("recurrence_superseding_deployment", row.TimelineAdvisoryGaps);
        Assert.False(report.AllVerified);
    }

    [Fact]
    public void Terraform_intent_and_runtime_remain_separate_until_the_exact_deployment_is_linked()
    {
        var snapshot = ProjectSnapshotScopeKey.Create(Scope, Guid.NewGuid());
        var resource = Guid.NewGuid();
        var declaration = new TerraformDeploymentPropertyTrace.Declaration(Scope, resource,
            "module.stores.azurerm_storage_account.this", "git-revision", Guid.NewGuid(), false);
        var deployment = new TerraformDeploymentPropertyTrace.Deployment(Scope, resource, declaration.ModuleAddress,
            declaration.SourceRevision, Guid.NewGuid(), Guid.NewGuid(), Now.AddMinutes(-3), false);
        var runtime = new TerraformDeploymentPropertyTrace.Observation(snapshot, resource, deployment.DeploymentId,
            Guid.NewGuid(), Now.AddMinutes(-1), true);

        var linked = TerraformDeploymentPropertyTrace.Build(snapshot, resource, declaration, deployment, runtime, Now);
        Assert.True(linked.MatchesDeploymentLineage);
        Assert.True(linked.DivergesFromIntent);
        Assert.False(linked.Deployment!.Deployed);

        var foreign = TerraformDeploymentPropertyTrace.Build(snapshot, resource, declaration, deployment,
            runtime with { Scope = ProjectSnapshotScopeKey.Create(Scope, Guid.NewGuid()) }, Now);
        Assert.Null(foreign.Observation);
        Assert.Null(foreign.DivergesFromIntent);

        var unlinked = TerraformDeploymentPropertyTrace.Build(snapshot, resource, declaration,
            deployment with { SourceRevision = "older" }, runtime, Now);
        Assert.Null(unlinked.Deployment);
        Assert.Equal(runtime, unlinked.Observation);
        Assert.False(unlinked.MatchesDeploymentLineage);
        Assert.Null(unlinked.DivergesFromIntent);
    }

    [Fact]
    public void Pinned_graph_edges_can_warn_of_shared_dns_but_cannot_infer_independence()
    {
        var scope = new OperationalDependencyScope(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId);
        var stamp = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "inventory-1", Now.UtcDateTime);
        OperationalDependencyNode[] nodes = [
            new("primary", "Primary", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new("standby", "Standby", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Standard),
            new("resolver", "Resolver", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard),
        ];
        OperationalDependencyEdge Edge(string dependent, ProvenanceKind provenance) => new(dependent, "resolver",
            OperationalDependencyKind.DnsConfiguration, new(OperationalDependencyRequirement.Required),
            new(stamp, "dns-binding-" + dependent, "requires-resolver", provenance, null));

        var observed = new OperationalDependencyGraph(scope, stamp, nodes,
            [Edge("primary", ProvenanceKind.ObservedFact), Edge("standby", ProvenanceKind.ObservedFact)]);
        Assert.Equal(FailureDomainIndependence.Verdict.Shared,
            FailureDomainIndependence.InspectRecordedGraph(observed, "primary", "standby").State);

        var partial = new OperationalDependencyGraph(scope, stamp, nodes, [Edge("primary", ProvenanceKind.ObservedFact)]);
        Assert.Equal(FailureDomainIndependence.Verdict.Unknown,
            FailureDomainIndependence.InspectRecordedGraph(partial, "primary", "standby").State);
    }

    [Fact]
    public void Shared_dns_is_visible_and_a_missing_identity_read_does_not_prove_independence()
    {
        var scope = new OperationalDependencyScope(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId);
        var snapshot = Guid.NewGuid();
        var dns = new FailureDomainIndependence.Domain(FailureDomainIndependence.Kind.Dns, "resolver-a");
        var left = new FailureDomainIndependence.Route(scope, snapshot, "primary", [dns],
            [FailureDomainIndependence.Kind.Dns, FailureDomainIndependence.Kind.Identity]);
        var right = new FailureDomainIndependence.Route(scope, snapshot, "secondary", [dns],
            [FailureDomainIndependence.Kind.Dns]);
        FailureDomainIndependence.Kind[] required = [FailureDomainIndependence.Kind.Dns, FailureDomainIndependence.Kind.Identity];

        var shared = FailureDomainIndependence.Compare(scope, snapshot, left, right, required);
        Assert.Equal(FailureDomainIndependence.Verdict.Shared, shared.State);
        Assert.Equal(dns, Assert.Single(shared.Shared));
        Assert.Equal(FailureDomainIndependence.Verdict.Unknown, FailureDomainIndependence.Compare(scope, snapshot, left,
            right with { Dependencies = [dns with { Id = "resolver-b" }] }, required).State);
        Assert.Equal(FailureDomainIndependence.Verdict.IndependentWithinCoverage, FailureDomainIndependence.Compare(scope, snapshot, left,
            right with { Dependencies = [dns with { Id = "resolver-b" }], VerifiedClasses = required }, required).State);
        Assert.Equal(FailureDomainIndependence.Verdict.Unknown, FailureDomainIndependence.Compare(scope, snapshot, left,
            right with { SnapshotId = Guid.NewGuid() }, required).State);
    }
}
