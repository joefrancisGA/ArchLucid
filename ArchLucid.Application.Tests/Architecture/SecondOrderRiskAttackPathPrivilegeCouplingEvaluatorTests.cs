using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Persistence.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SecondOrderRiskAttackPathPrivilegeCouplingEvaluatorTests
{
    private static readonly Guid SharedPathId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OtherPathId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ResourceId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public void Evaluate_emits_path_hypothesis_when_two_candidates_share_attack_path()
    {
        IReadOnlyList<SystemicRootCauseCandidate> candidates =
        [
            new() { CorrelatedAttackPathIds = [SharedPathId.ToString("D")] },
            new() { CorrelatedAttackPathIds = [SharedPathId.ToString("D")] },
        ];

        SecondOrderRiskAttackPathPrivilegeCouplingEvaluator.Result result =
            SecondOrderRiskAttackPathPrivilegeCouplingEvaluator.Evaluate(candidates, []);

        result.SecondOrderAdvisoryGaps.Should()
            .Contain($"privilege_concentration_hypothesis:path:{SharedPathId:D}");
        result.EvidenceGaps.Should().Contain("attack_path_hop_bodies_unavailable_for_privilege_coupling");
    }

    [Fact]
    public void Evaluate_emits_resource_gap_when_hops_load_for_shared_path()
    {
        IReadOnlyList<SystemicRootCauseCandidate> candidates =
        [
            new() { CorrelatedAttackPathIds = [SharedPathId.ToString("D")] },
            new() { CorrelatedAttackPathIds = [SharedPathId.ToString("D")] },
        ];

        List<SecurityEvidencePathWithHops> paths =
        [
            new(
                new SecurityEvidencePathRecord { PathId = SharedPathId },
                [new SecurityEvidencePathHopRecord { CloudResourceId = ResourceId }]),
            new(
                new SecurityEvidencePathRecord { PathId = OtherPathId },
                []),
        ];

        SecondOrderRiskAttackPathPrivilegeCouplingEvaluator.Result result =
            SecondOrderRiskAttackPathPrivilegeCouplingEvaluator.Evaluate(candidates, paths);

        result.SecondOrderAdvisoryGaps.Should()
            .Contain($"privilege_concentration:resource:{ResourceId:D}".ToLowerInvariant());
        result.EvidenceGaps.Should().BeEmpty();
    }
}