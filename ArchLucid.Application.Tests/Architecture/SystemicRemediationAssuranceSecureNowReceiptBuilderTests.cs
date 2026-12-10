using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SystemicRemediationAssuranceSecureNowReceiptBuilderTests
{
    [Fact]
    public void Build_uses_attack_path_world_and_securenow_scope()
    {
        Guid pathId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        Guid cloudResourceId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        SystemicRootCauseCandidateResponse candidates = new()
        {
            Candidates =
            [
                new SystemicRootCauseCandidate
                {
                    CandidateId = "cause-1",
                    SharedModuleReferenceId = "module/shared",
                    CorrelatedAttackPathIds = [pathId.ToString("D")],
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

        SecurityEvidencePathWithHops[] attackPaths =
        [
            new(
                new SecurityEvidencePathRecord { PathId = pathId },
                [
                    new SecurityEvidencePathHopRecord
                    {
                        CloudResourceId = cloudResourceId,
                        ProvenanceKind = ProvenanceKind.ObservedFact,
                    },
                ]),
        ];

        SystemicRemediationAssuranceReceiptResponse receipt =
            SystemicRemediationAssuranceSecureNowReceiptBuilder.Build("run-1", candidates, advisory, attackPathsWithHops: attackPaths);

        receipt.Scope.Should().Be(SystemicRemediationAssuranceSecureNowReceiptBuilder.Scope);
        receipt.Product.Should().Be("SecureNow");
        receipt.Worlds.Should().ContainSingle();
        receipt.Worlds[0].WorldId.Should().Be(SystemicRemediationAssuranceSecureNowReceiptBuilder.WorldId);
        receipt.AttributionByInstanceKey.Should().ContainKey(cloudResourceId.ToString("D").ToLowerInvariant());
        receipt.EvidenceGaps.Should().Contain("architecture_run_projection_not_emitted_for_securenow");
        receipt.EvidenceGaps.Should().NotContain("securenow_projection_stub_same_as_archlucid_read_models");
        receipt.EvidenceGaps.Should().NotContain("attack_path_hop_bodies_unavailable");
    }

    [Fact]
    public void Build_does_not_fallback_to_path_id_when_hop_bodies_lack_cloud_resource_id()
    {
        Guid pathId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        SystemicRootCauseCandidateResponse candidates = new()
        {
            Candidates =
            [
                new SystemicRootCauseCandidate
                {
                    CandidateId = "cause-1",
                    SharedModuleReferenceId = "module/shared",
                    CorrelatedAttackPathIds = [pathId.ToString("D")],
                    AttributionStatus = SystemicRootCauseAttributionStatus.Candidate,
                },
            ],
        };

        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            PortfolioProposalBinding = new SystemicRootCausePortfolioProposalBinding
            {
                InventorySnapshotId = Guid.NewGuid(),
            },
        };

        SecurityEvidencePathWithHops[] attackPaths =
        [
            new(
                new SecurityEvidencePathRecord { PathId = pathId },
                [
                    new SecurityEvidencePathHopRecord
                    {
                        ProvenanceKind = ProvenanceKind.ObservedFact,
                    },
                ]),
        ];

        SystemicRemediationAssuranceReceiptResponse receipt =
            SystemicRemediationAssuranceSecureNowReceiptBuilder.Build("run-1", candidates, advisory, attackPathsWithHops: attackPaths);

        receipt.AttributionByInstanceKey.Should().NotContainKey(pathId.ToString("D").ToLowerInvariant());
        receipt.EvidenceGaps.Should().Contain("attack_path_hop_cloud_resource_id_missing");
    }
}