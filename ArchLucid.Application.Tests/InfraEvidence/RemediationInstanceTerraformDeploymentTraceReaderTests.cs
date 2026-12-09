using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class RemediationInstanceTerraformDeploymentTraceReaderTests
{
    [Fact]
    public void TryRead_reports_lineage_when_execution_and_verification_align()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid resourceId = Guid.NewGuid();
        Guid executionId = Guid.NewGuid();
        Guid verificationId = Guid.NewGuid();
        Guid versionId = Guid.NewGuid();
        DateTimeOffset asOf = new(2026, 12, 9, 16, 0, 0, TimeSpan.Zero);
        string digest = new string('b', 64);

        RemediationInstanceRecord instance = new()
        {
            CloudResourceId = resourceId,
            PatternKey = "module.storage",
            PatternVersionId = versionId,
            ExecutionSnapshotId = executionId,
            VerificationSnapshotId = verificationId,
            ChangeImplementedUtc = asOf.UtcDateTime.AddMinutes(-10),
            VerifiedUtc = asOf.UtcDateTime,
            VerificationResultJson = $$"""
                {"passed":true,"verificationSnapshotId":"{{verificationId}}"}
                """,
        };

        AdvisoryRemediationEvidence advisory = new() { FixedDeploymentArtifactSha256 = digest };
        RemediationDeploymentProofReadback proof = new("current", digest);

        var trace = RemediationInstanceTerraformDeploymentTraceReader.TryRead(scope, instance, proof, advisory, asOf);

        trace.Should().NotBeNull();
        trace!.MatchesDeploymentLineage.Should().BeTrue();
        trace.AuthorizesExecution.Should().BeFalse();
    }
}