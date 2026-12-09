using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.Reviews;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class EvidenceAcquisitionReviewWorkBridgeTests
{
    [Fact]
    public void ToReviewEvidenceRead_preserves_cost_and_mandatory_flag()
    {
        Guid projectId = Guid.NewGuid();
        EvidenceAcquisitionInvestigationCandidate candidate = new()
        {
            CandidateId = "probe-1",
            HypothesisKey = "h",
            EvidenceQuestion = "q",
            ScopeKey = "tenant-a",
            MarginalValue = EvidenceAcquisitionMarginalValue.FromOrdinalRank(4),
            EstimatedAzureApiCalls = 2,
            EstimatedWorkerMilliseconds = 30,
            MandatoryCriticalInvestigation = true,
        };

        ReviewEvidenceRead read = EvidenceAcquisitionReviewWorkBridge.ToReviewEvidenceRead(candidate, projectId);

        read.EvidenceId.Should().Be("probe-1");
        read.ProjectId.Should().Be(projectId);
        read.Cost.AzureCalls.Should().Be(2);
        read.Cost.WorkerMilliseconds.Should().Be(30);
        read.Required.Should().BeTrue();
    }
}