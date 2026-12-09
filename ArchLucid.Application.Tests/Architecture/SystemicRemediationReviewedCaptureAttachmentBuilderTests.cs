using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRemediationReviewedCaptureAttachmentBuilderTests
{
    [Fact]
    public void Build_emits_stable_digest()
    {
        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            RecommendedOptionId = "shared-module:cand",
            PortfolioProposalBinding = new SystemicRootCausePortfolioProposalBinding
            {
                InventorySnapshotId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            },
        };

        SystemicRemediationReviewedCaptureAttachment attachment =
            SystemicRemediationReviewedCaptureAttachmentBuilder.Build("run-1", advisory);

        attachment.AttachmentDigestSha256.Should().HaveLength(64);
        attachment.AttachmentDigestSha256.Should().Be(SystemicRemediationReviewedCaptureAttachmentBuilder.ComputeDigest(attachment));
    }
}