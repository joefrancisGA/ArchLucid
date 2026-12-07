using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;
using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TemporalAttackPathCompatibilityClassifierTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly ProjectSnapshotScopeKey Scope = ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
    private static readonly TemporalRequirement Left = new(Guid.NewGuid(), "hop-left");
    private static readonly TemporalRequirement Right = new(Guid.NewGuid(), "hop-right");
    private static readonly TemporalRequirement Inherited = new(Guid.NewGuid(), "inherited-control");

    [Fact]
    public void Phantom_path_from_mutually_exclusive_states_is_incompatible()
    {
        var bindings = Bindings();
        var observations = new[] { Row(Left, 0, 6), Row(Right, 6, 12), Row(Inherited, 0, 12) };

        var assessment = TemporalAttackPathCompatibilityClassifier.Assess(
            Scope,
            PathTemporalSemantics.SimultaneousState,
            bindings,
            observations);

        assessment.Outcome.Should().Be(TemporalAttackPathCompatibilityOutcome.Incompatible);
        assessment.CommonEffectiveFromUtc.Should().BeNull();
    }

    [Fact]
    public void Genuine_overlap_supports_only_the_common_effective_interval()
    {
        var assessment = TemporalAttackPathCompatibilityClassifier.Assess(
            Scope,
            PathTemporalSemantics.SimultaneousState,
            Bindings(),
            [Row(Right, 4, 9), Row(Inherited, 5, 7), Row(Left, 1, 10)]);

        assessment.Outcome.Should().Be(TemporalAttackPathCompatibilityOutcome.Compatible);
        assessment.CommonEffectiveFromUtc.Should().Be(Start.AddMinutes(5));
        assessment.CommonEffectiveUntilUtc.Should().Be(Start.AddMinutes(7));
    }

    [Theory]
    [InlineData("substituted-receipt")]
    [InlineData("recreated-resource")]
    [InlineData("sequential-semantics")]
    public void Wrong_binding_or_semantics_stays_unknown(string variant)
    {
        TemporalAttackPathCompatibilityAssessment assessment = variant switch
        {
            "substituted-receipt" => TemporalAttackPathCompatibilityClassifier.Assess(
                Scope,
                PathTemporalSemantics.SimultaneousState,
                Bindings(),
                [Row(Left, 0, 10) with { EvidenceId = "wrong-receipt" }, Row(Right, 0, 10), Row(Inherited, 0, 10)]),
            "recreated-resource" => TemporalAttackPathCompatibilityClassifier.Assess(
                Scope,
                PathTemporalSemantics.SimultaneousState,
                Bindings(),
                [Row(Left, 0, 10) with { Subject = Left with { ResourceId = Guid.NewGuid() } }, Row(Right, 0, 10), Row(Inherited, 0, 10)]),
            "sequential-semantics" => TemporalAttackPathCompatibilityClassifier.Assess(
                Scope,
                PathTemporalSemantics.SequentialWithPrerequisites,
                Bindings(),
                [Row(Left, 0, 10), Row(Right, 0, 10), Row(Inherited, 0, 10)]),
            _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, null),
        };

        assessment.Outcome.Should().Be(TemporalAttackPathCompatibilityOutcome.Unknown);
    }

    private static IReadOnlyList<TemporalPathAssertionBinding> Bindings() =>
    [
        new(Left, Receipt(Left)),
        new(Right, Receipt(Right)),
        new(Inherited, Receipt(Inherited)),
    ];

    private static string Receipt(TemporalRequirement subject) => "receipt-" + subject.AssertionKey;

    private static TemporalObservation Row(TemporalRequirement subject, int from, int until) =>
        new(
            Scope,
            subject,
            Receipt(subject),
            Start,
            Start.AddMinutes(15),
            Start.AddMinutes(from + 1),
            Start.AddMinutes(16),
            Start.AddMinutes(from),
            Start.AddMinutes(until),
            TimeSpan.Zero,
            "pinned-version",
            true);
}