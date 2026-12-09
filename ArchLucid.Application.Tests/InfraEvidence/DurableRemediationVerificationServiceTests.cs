using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class DurableRemediationVerificationServiceTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Evaluate_maps_verified_and_partial_instances()
    {
        Guid instanceA = Guid.NewGuid();
        Guid instanceB = Guid.NewGuid();
        Guid resourceA = Guid.NewGuid();
        Guid resourceB = Guid.NewGuid();
        Guid deploymentId = Guid.NewGuid();

        DurableRemediationVerificationRequest request = new()
        {
            SourceRevision = "rev-1",
            SourceEvidenceId = Guid.NewGuid(),
            Targets =
            [
                new() { InstanceId = instanceA, ResourceId = resourceA },
                new() { InstanceId = instanceB, ResourceId = resourceB },
            ],
            Deployments =
            [
                new()
                {
                    InstanceId = instanceA,
                    ResourceId = resourceA,
                    SourceRevision = "rev-1",
                    DeploymentId = deploymentId,
                    DeployedUtc = Now.AddMinutes(-5),
                },
            ],
            Observations =
            [
                new()
                {
                    InstanceId = instanceA,
                    ResourceId = resourceA,
                    DeploymentId = deploymentId,
                    ObservedUtc = Now.AddMinutes(-2),
                    ExpiresUtc = Now.AddMinutes(10),
                    EvidenceId = Guid.NewGuid(),
                    ControlEffective = true,
                },
            ],
        };

        DurableRemediationVerificationService service = new();
        DurableRemediationVerificationResponse response = service.Evaluate(Scope, request, Now);

        response.AuthorizesExecution.Should().BeFalse();
        response.AllInstancesVerified.Should().BeFalse();
        response.Instances.Should().Contain(row =>
            row.InstanceId == instanceA && row.MilestoneStatus == DurableRemediationMilestoneStatus.Verified);
        response.Instances.Should().Contain(row =>
            row.InstanceId == instanceB && row.MilestoneStatus == DurableRemediationMilestoneStatus.SourceCorrected);
    }

    [Fact]
    public void Evaluate_rejects_deployment_with_mismatched_source_revision()
    {
        Guid instanceId = Guid.NewGuid();
        Guid resourceId = Guid.NewGuid();
        Guid deploymentId = Guid.NewGuid();

        DurableRemediationVerificationRequest request = new()
        {
            SourceRevision = "corrected",
            SourceEvidenceId = Guid.NewGuid(),
            Targets = [new() { InstanceId = instanceId, ResourceId = resourceId }],
            Deployments =
            [
                new()
                {
                    InstanceId = instanceId,
                    ResourceId = resourceId,
                    SourceRevision = "stale",
                    DeploymentId = deploymentId,
                    DeployedUtc = Now.AddMinutes(-3),
                },
            ],
        };

        DurableRemediationVerificationService service = new();
        DurableRemediationVerificationResponse response = service.Evaluate(Scope, request, Now);

        Assert.Equal(DurableRemediationMilestoneStatus.SourceCorrected, Assert.Single(response.Instances).MilestoneStatus);
    }
}