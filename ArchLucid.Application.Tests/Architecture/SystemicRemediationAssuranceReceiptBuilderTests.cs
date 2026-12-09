using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRemediationAssuranceReceiptBuilderTests
{
    [Fact]
    public void Build_projects_attribution_plan_and_evidence_gaps()
    {
        SystemicRootCauseCandidateResponse candidates = new()
        {
            Candidates =
            [
                new SystemicRootCauseCandidate
                {
                    CandidateId = "cand-1",
                    AttributionStatus = SystemicRootCauseAttributionStatus.Confirmed,
                    SharedModuleReferenceId = "module.shared",
                    AffectedTerraformResourceNodeIds = ["tf-node-a"],
                    CorrelatedFindingIds = ["finding-1"],
                },
            ],
        };

        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            RecommendedOptionId = "shared-module:cand-1",
            BenefitDedup = new SystemicBenefitDedupSummary { DedupedModeledCoveragePoints = 10 },
        };

        SystemicRemediationAssuranceReceiptResponse receipt =
            SystemicRemediationAssuranceReceiptBuilder.Build("run-1", candidates, advisory);

        receipt.AuthorizesExecution.Should().BeFalse();
        receipt.AttributionByInstanceKey.Should().ContainKey("tf-node-a");
        receipt.Plan!.Benefit.Should().Be(10);
        receipt.EvidenceGaps.Should().Contain("durable_checkpoints_not_projected");
    }
}