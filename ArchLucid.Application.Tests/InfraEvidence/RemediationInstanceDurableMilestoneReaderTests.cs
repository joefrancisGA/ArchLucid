using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class RemediationInstanceDurableMilestoneReaderTests
{
    [Fact]
    public void TryRead_maps_verified_when_proof_is_current_and_verification_passed()
    {
        Guid snapshotId = Guid.NewGuid();
        RemediationInstanceRecord instance = new()
        {
            InstanceId = Guid.NewGuid(),
            CloudResourceId = Guid.NewGuid(),
            ExecutionSnapshotId = snapshotId,
            VerificationSnapshotId = snapshotId,
            VerificationResultJson = $$"""
                {"passed":true,"verificationSnapshotId":"{{snapshotId}}","verifiedDeploymentArtifactSha256":"{{new string('a', 64)}}"}
                """,
        };

        RemediationDeploymentProofReadback proof = new("current", new string('a', 64));
        DurableRemediationInstanceMilestone? milestone = RemediationInstanceDurableMilestoneReader.TryRead(instance, proof);

        milestone!.MilestoneStatus.Should().Be(DurableRemediationMilestoneStatus.Verified);
    }
}