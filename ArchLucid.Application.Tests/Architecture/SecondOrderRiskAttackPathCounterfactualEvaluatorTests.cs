using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

public sealed class SecondOrderRiskAttackPathCounterfactualEvaluatorTests
{
    private static readonly Guid PathA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid PathB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void Evaluate_emits_removed_paths_outside_recommended_candidate()
    {
        IReadOnlyList<SystemicRootCauseCandidate> candidates =
        [
            new() { CandidateId = "module-a", CorrelatedAttackPathIds = [PathA.ToString("D")] },
            new() { CandidateId = "module-b", CorrelatedAttackPathIds = [PathB.ToString("D")] },
        ];

        List<string> gaps = SecondOrderRiskAttackPathCounterfactualEvaluator.Evaluate(
            candidates,
            "shared-module:module-a");

        gaps.Should().Equal($"attack_path_counterfactual:removed:{PathB:D}");
    }

    [Fact]
    public void Evaluate_empty_when_recommended_candidate_not_found()
    {
        IReadOnlyList<SystemicRootCauseCandidate> candidates =
        [
            new() { CandidateId = "module-a", CorrelatedAttackPathIds = [PathA.ToString("D")] },
        ];

        SecondOrderRiskAttackPathCounterfactualEvaluator
            .Evaluate(candidates, "shared-module:missing")
            .Should()
            .BeEmpty();
    }
}