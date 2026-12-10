using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Persistence.InfraEvidence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SecondOrderRiskAttackPathIncrementalInvalidationEvaluatorTests
{
    private static readonly Guid PathA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid PathB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void Evaluate_emits_invalidated_and_retained_tokens()
    {
        IReadOnlyList<SystemicRootCauseCandidate> candidates =
        [
            new() { CandidateId = "module-a", CorrelatedAttackPathIds = [PathA.ToString("D")] },
            new() { CandidateId = "module-b", CorrelatedAttackPathIds = [PathB.ToString("D")] },
        ];

        List<string> gaps = SecondOrderRiskAttackPathIncrementalInvalidationEvaluator.Evaluate(
            candidates,
            "shared-module:module-a",
            []);

        gaps.Should().Contain($"attack_path_incremental:invalidated:{PathB:D}");
        gaps.Should().Contain($"attack_path_incremental:retained:{PathA:D}");
    }

    [Fact]
    public void Evaluate_marks_unresolved_when_invalidated_path_hops_lack_cloud_resource()
    {
        IReadOnlyList<SystemicRootCauseCandidate> candidates =
        [
            new() { CandidateId = "module-a", CorrelatedAttackPathIds = [PathA.ToString("D")] },
            new() { CandidateId = "module-b", CorrelatedAttackPathIds = [PathB.ToString("D")] },
        ];

        List<SecurityEvidencePathWithHops> paths =
        [
            new(
                new SecurityEvidencePathRecord { PathId = PathB },
                [new SecurityEvidencePathHopRecord { CloudResourceId = null }]),
        ];

        List<string> gaps = SecondOrderRiskAttackPathIncrementalInvalidationEvaluator.Evaluate(
            candidates,
            "shared-module:module-a",
            paths);

        gaps.Should().Contain($"attack_path_incremental:unresolved:{PathB:D}");
    }
}