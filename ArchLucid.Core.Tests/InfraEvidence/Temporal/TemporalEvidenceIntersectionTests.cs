using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;
using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TemporalEvidenceIntersectionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);
    private static readonly ProjectSnapshotScopeKey Scope = NewScope();
    private static readonly TemporalRequirement A = new(Guid.Parse("00000000-0000-0000-0000-000000000001"), "first");
    private static readonly TemporalRequirement B = new(Guid.Parse("00000000-0000-0000-0000-000000000002"), "second");

    [Fact]
    public void Intersects_explicit_validity_after_conservatively_accounting_for_clock_uncertainty()
    {
        var result = TemporalEvidenceIntersection.Assess(Scope, [A, B], [Row(A, -9, -2, 3, 1), Row(B, -7, -1, 4, 2)]);
        result.Status.Should().Be(TemporalIntersectionOutcome.Coherent);
        result.CommonFromUtc.Should().Be(Now.AddMinutes(-5));
        result.CommonUntilUtc.Should().Be(Now.AddMinutes(2));
        result.Unresolved.Should().BeEmpty();
    }

    [Fact]
    public void Touching_half_open_windows_are_not_a_common_state()
    {
        var assessment = TemporalEvidenceIntersection.Assess(
            Scope,
            [A, B],
            [Row(A, -10, -6, -5, 0), Row(B, -5, -3, -1, 0)]);
        assessment.Status.Should().Be(TemporalIntersectionOutcome.Incompatible);
        assessment.CommonFromUtc.Should().BeNull();
    }

    [Theory]
    [InlineData("no-continuity")]
    [InlineData("missing-bounds")]
    [InlineData("missing-version")]
    [InlineData("ambiguous")]
    [InlineData("foreign")]
    public void Observation_or_ingestion_time_does_not_manufacture_continuity(string variant)
    {
        var first = Row(A, -10, -5, 1, 0);
        var second = Row(B, -9, -3, 2, 0);
        TemporalObservation[] rows = variant switch
        {
            "no-continuity" => [first with { ContinuityVerified = false }, second],
            "missing-bounds" => [first with { EffectiveUntilUtc = null }, second],
            "missing-version" => [first with { ResourceVersion = null }, second],
            "ambiguous" => [first, first with { EvidenceId = "duplicate" }, second],
            _ => [first with { Scope = NewScope() }, second],
        };

        var result = TemporalEvidenceIntersection.Assess(Scope, [A, B], rows);
        result.Status.Should().Be(TemporalIntersectionOutcome.Unknown);
        result.CommonUntilUtc.Should().BeNull();
    }

    private static TemporalObservation Row(TemporalRequirement subject, int from, int observed, int until, int uncertainty) =>
        new(Scope, subject, "evidence-" + subject.AssertionKey, Now.AddMinutes(observed - 1),
            Now.AddMinutes(observed + 1), Now.AddMinutes(observed), Now, Now.AddMinutes(from),
            Now.AddMinutes(until), TimeSpan.FromMinutes(uncertainty), "etag-1", true);

    private static ProjectSnapshotScopeKey NewScope() =>
        ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
}