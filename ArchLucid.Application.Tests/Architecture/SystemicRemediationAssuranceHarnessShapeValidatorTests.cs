using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRemediationAssuranceHarnessShapeValidatorTests
{
    [Fact]
    public void Validate_accepts_builder_shaped_receipt()
    {
        SystemicRootCauseCandidateResponse candidates = new()
        {
            Candidates =
            [
                new()
                {
                    CandidateId = "cand-a",
                    SharedModuleReferenceId = "module.shared",
                    AttributionStatus = SystemicRootCauseAttributionStatus.Confirmed,
                    AffectedTerraformResourceNodeIds = ["alpha"],
                    CorrelatedFindingIds = ["finding-1"],
                },
            ],
        };

        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            RecommendedOptionId = "shared-module:cand-a",
            BenefitDedup = new SystemicBenefitDedupSummary { DedupedModeledCoveragePoints = 4 },
        };

        SystemicRemediationAssuranceReceiptResponse receipt =
            SystemicRemediationAssuranceReceiptBuilder.Build("run", candidates, advisory);

        SystemicRemediationAssuranceHarnessShapeValidationResult result =
            SystemicRemediationAssuranceHarnessShapeValidator.Validate(receipt);

        result.IsValid.Should().BeTrue();
        result.PromotionAuthorized.Should().BeFalse();
    }
}