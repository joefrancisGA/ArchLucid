using ArchLucid.Application.Governance;
using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TemporalEvidenceDecisionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 1, 0, 0, TimeSpan.Zero);
    private static readonly ProjectSnapshotScopeKey Scope = NewScope();
    private static readonly Requirement A = new(Guid.Parse("00000000-0000-0000-0000-000000000001"), "first");
    private static readonly Requirement B = new(Guid.Parse("00000000-0000-0000-0000-000000000002"), "second");

    [Fact]
    public void Intersects_explicit_validity_after_conservatively_accounting_for_clock_uncertainty()
    {
        var result = Assess(Scope, [A, B], [Row(A, -9, -2, 3, 1), Row(B, -7, -1, 4, 2)]);
        Assert.Equal(Outcome.Coherent, result.Status);
        Assert.Equal(Now.AddMinutes(-5), result.CommonFromUtc);
        Assert.Equal(Now.AddMinutes(2), result.CommonUntilUtc);
        Assert.Empty(result.Unresolved);
    }

    [Fact]
    public void Touching_half_open_windows_are_not_a_common_state()
    {
        var assessment = Assess(Scope, [A, B], [Row(A, -10, -6, -5, 0), Row(B, -5, -3, -1, 0)]);
        Assert.Equal(Outcome.Incompatible, assessment.Status);
        Assert.Null(assessment.CommonFromUtc);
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
        Observation[] rows = variant switch
        {
            "no-continuity" => [first with { ContinuityVerified = false }, second],
            "missing-bounds" => [first with { EffectiveUntilUtc = null }, second],
            "missing-version" => [first with { ResourceVersion = null }, second],
            "ambiguous" => [first, first with { EvidenceId = "duplicate" }, second],
            _ => [first with { Scope = NewScope() }, second],
        };

        var result = Assess(Scope, [A, B], rows);
        Assert.Equal(Outcome.Unknown, result.Status);
        Assert.Null(result.CommonUntilUtc);
    }

    [Fact]
    public void Read_only_recollection_uses_a_bounded_budget_and_selects_only_the_missing_subject()
    {
        var first = Row(A, -10, -5, 1, 0);
        var plan = TemporalRecollectionPlanner.Build(Scope, [B, A], [first], 2, 1, Now, Now.AddMinutes(1));
        Assert.Equal(B, Assert.Single(plan.Next));
        Assert.Empty(plan.Deferred);
        Assert.False(plan.ResolvesEvidence);

        var expired = TemporalRecollectionPlanner.Build(Scope, [A, B], [first], 2, 1, Now, Now);
        Assert.Empty(expired.Next);
        Assert.Equal(B, Assert.Single(expired.Deferred));
        Assert.Equal("recollection-budget-exhausted:missing-ambiguous-or-unproven-validity", expired.Reason);
        var incompatible = TemporalRecollectionPlanner.Build(Scope, [A, B],
            [Row(A, -10, -6, -5, 0), Row(B, -5, -3, -1, 0)], 2, 0, Now, Now);
        Assert.Empty(incompatible.Next);
        Assert.Equal(2, incompatible.Deferred.Count);
        Assert.Equal("recollection-budget-exhausted:no-common-effective-interval", incompatible.Reason);
        var foreign = TemporalRecollectionPlanner.Build(Scope, [A], [first with { Scope = NewScope() }], 2, 0, Now, Now.AddMinutes(1));
        Assert.Empty(foreign.Next);
        Assert.Equal("unbound-observation", foreign.Reason);
    }

    [Theory]
    [InlineData(FindingSeverity.Info)]
    [InlineData(FindingSeverity.Critical)]
    public void Shared_readiness_and_commit_validator_holds_a_marked_conclusion_without_package_pins(FindingSeverity severity)
    {
        var conclusion = new Finding { FindingId = "check-window", Severity = severity };
        var header = new RunRecord();
        Assert.Empty(FindingEvidenceReferentialIntegrityValidator.GetBlockingReasons(header, [conclusion]));

        TemporalConclusionGate.MarkConclusiveFinding(conclusion, Assess(Scope, [A, B], [Row(A, -8, -4, 0, 0)]));
        Assert.Contains("unresolved evidence timing", Assert.Single(
            FindingEvidenceReferentialIntegrityValidator.GetBlockingReasons(header, [conclusion])));

        TemporalConclusionGate.MarkConclusiveFinding(conclusion, Assess(Scope, [A], [Row(A, -8, -4, 0, 0)]));
        Assert.Single(FindingEvidenceReferentialIntegrityValidator.GetBlockingReasons(header, [conclusion]));
    }

    private static Observation Row(Requirement subject, int from, int observed, int until, int uncertainty) =>
        new(Scope, subject, "evidence-" + subject.AssertionKey, Now.AddMinutes(observed - 1),
            Now.AddMinutes(observed + 1), Now.AddMinutes(observed), Now, Now.AddMinutes(from),
            Now.AddMinutes(until), TimeSpan.FromMinutes(uncertainty), "etag-1", true);

    private static ProjectSnapshotScopeKey NewScope() =>
        ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
}
