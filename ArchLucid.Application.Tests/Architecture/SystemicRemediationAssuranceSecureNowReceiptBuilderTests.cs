using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRemediationAssuranceSecureNowReceiptBuilderTests
{
    [Fact]
    public void Build_uses_attack_path_world_and_securenow_scope()
    {
        SystemicRootCauseCandidateResponse candidates = new()
        {
            Candidates =
            [
                new SystemicRootCauseCandidate
                {
                    CandidateId = "cause-1",
                    SharedModuleReferenceId = "module/shared",
                    CorrelatedAttackPathIds = ["path-alpha", "path-beta"],
                    AttributionStatus = SystemicRootCauseAttributionStatus.Candidate,
                },
            ],
        };

        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            RecommendedOptionId = "shared-module:fix",
            PortfolioProposalBinding = new SystemicRootCausePortfolioProposalBinding
            {
                InventorySnapshotId = Guid.NewGuid(),
            },
        };

        SystemicRemediationAssuranceReceiptResponse receipt =
            SystemicRemediationAssuranceSecureNowReceiptBuilder.Build("run-1", candidates, advisory);

        receipt.Scope.Should().Be(SystemicRemediationAssuranceSecureNowReceiptBuilder.Scope);
        receipt.Product.Should().Be("SecureNow");
        receipt.Worlds.Should().ContainSingle();
        receipt.Worlds[0].WorldId.Should().Be(SystemicRemediationAssuranceSecureNowReceiptBuilder.WorldId);
        receipt.AttributionByInstanceKey.Should().ContainKeys("path-alpha", "path-beta");
        receipt.EvidenceGaps.Should().Contain("architecture_run_projection_not_emitted_for_securenow");
        receipt.EvidenceGaps.Should().NotContain("securenow_projection_stub_same_as_archlucid_read_models");
    }
}