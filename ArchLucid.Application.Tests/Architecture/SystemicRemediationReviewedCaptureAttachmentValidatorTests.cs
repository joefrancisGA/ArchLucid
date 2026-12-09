using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRemediationReviewedCaptureAttachmentValidatorTests
{
    [Fact]
    public void TryValidate_accepts_attachment_matching_current_advisory()
    {
        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            RecommendedOptionId = "shared-module:cand",
            PortfolioProposalBinding = new SystemicRootCausePortfolioProposalBinding
            {
                InventorySnapshotId = Guid.NewGuid(),
            },
        };

        SystemicRemediationReviewedCaptureAttachment attachment =
            SystemicRemediationReviewedCaptureAttachmentBuilder.Build("run-1", advisory);

        SystemicRemediationReviewedCaptureAttachmentValidator.TryValidate("run-1", attachment, advisory, out string? failure)
            .Should().BeTrue();
        failure.Should().BeNull();
    }
}