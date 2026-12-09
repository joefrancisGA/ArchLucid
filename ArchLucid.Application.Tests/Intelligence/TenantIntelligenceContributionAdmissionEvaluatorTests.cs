using ArchLucid.Application.Intelligence;
using ArchLucid.Contracts.Intelligence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Intelligence;

[Trait("Category", "Unit")]
public sealed class TenantIntelligenceContributionAdmissionEvaluatorTests
{
    [Fact]
    public void Evaluate_blocks_training_without_opt_in()
    {
        TenantIntelligenceContributionAdmissionVerdict verdict =
            TenantIntelligenceContributionAdmissionEvaluator.Evaluate(new TenantIntelligenceContributionEnvelope
            {
                TenantId = "tenant-1",
                ContributionEpoch = "2026-12-09",
                Purpose = "shared-metadata-training",
                CoarseSignalType = "topology-density-band",
                TrainingPurposeOptIn = false,
            });

        verdict.Admitted.Should().BeFalse();
        verdict.BlockingReasons.Should().Contain("training_opt_in_required");
    }
}