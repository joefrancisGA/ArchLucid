using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingReadiness;

namespace ArchLucid.Application.Tests.InfraEvidence;

public sealed class RemediationTimingReadinessTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 21, 0, 0, TimeSpan.Zero);
    private const string Plan = "Update the scoped setting during an approved window.";
    private readonly ActionScope _scope = new(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Previously_reviewed_action_requires_a_fresh_rollback_receipt_at_the_execution_boundary()
    {
        var window = new ApprovedWindow(_scope, Guid.NewGuid(), Start, Start.AddHours(1));
        var expires = Start.AddMinutes(20);
        var original = new RollbackReceipt(_scope, Guid.NewGuid(), Start.AddMinutes(-5), expires);

        var atReview = Evaluate(_scope, Plan, Start.AddMinutes(5), window, original);

        // Explicitly test the "expired" state just after the receipt's expiry instant.
        var executionAt = expires.AddTicks(1);
        var atExecution = Evaluate(_scope, Plan, executionAt, window, original);

        Assert.True(atReview.TimingAndRollbackReady);
        Assert.Equal(WindowStatus.Open, atExecution.Window);
        Assert.Equal(RollbackStatus.Expired, atExecution.Rollback);
        Assert.False(atExecution.TimingAndRollbackReady);
        Assert.Equal(atReview.Recommendation, atExecution.Recommendation);
        Assert.True(Evaluate(_scope, Plan, executionAt, window,
            original with
            {
                EvidenceId = Guid.NewGuid(),
                TestedAt = executionAt,
                ExpiresAt = executionAt.AddMinutes(15)
            })
            .TimingAndRollbackReady);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(59, true)]
    [InlineData(60, false)]
    public void Recommendation_remains_visible_but_readiness_obeys_the_half_open_window(int minute, bool inside)
    {
        var window = new ApprovedWindow(_scope, Guid.NewGuid(), Start, Start.AddHours(1));
        var receipt = new RollbackReceipt(_scope, Guid.NewGuid(), Start.AddHours(-1), Start.AddHours(2));

        Review review = Evaluate(_scope, Plan, Start.AddMinutes(minute), window, receipt);

        Assert.Equal(Plan, review.Recommendation);
        Assert.Equal(inside ? WindowStatus.Open : WindowStatus.Outside, review.Window);
        Assert.Equal(inside, review.TimingAndRollbackReady);
    }

    [Theory]
    [InlineData("one-tick-before", true)]
    [InlineData("at-expiry", false)]
    [InlineData("wrong-target", false)]
    [InlineData("wrong-pattern", false)]
    [InlineData("wrong-project", false)]
    [InlineData("future-proof", false)]
    [InlineData("missing-proof", false)]
    public void Ready_plan_requires_a_fresh_rollback_receipt_for_that_exact_action(string variant, bool eligible)
    {
        var window = new ApprovedWindow(_scope, Guid.NewGuid(), Start, Start.AddHours(1));
        DateTimeOffset expires = Start.AddMinutes(30);
        var receipt = new RollbackReceipt(_scope, Guid.NewGuid(), Start.AddMinutes(-2), expires);

        DateTimeOffset at = variant == "at-expiry" ? expires : expires.AddTicks(-1);
        RollbackReceipt? proof = variant switch
        {
            "wrong-target" => receipt with { Scope = _scope with { TargetId = Guid.NewGuid() } },
            "wrong-pattern" => receipt with { Scope = _scope with { PatternVersionId = Guid.NewGuid() } },
            "wrong-project" => receipt with { Scope = _scope with { Project = ProjectScopeKey.Create(
                _scope.Project.TenantId, _scope.Project.WorkspaceId, Guid.NewGuid()) } },
            "future-proof" => receipt with { TestedAt = expires.AddHours(1), ExpiresAt = expires.AddHours(2) },
            "missing-proof" => null,
            _ => receipt,
        };

        Review review = Evaluate(_scope, Plan, at, window, proof);

        Assert.Equal(Plan, review.Recommendation);
        Assert.Equal(WindowStatus.Open, review.Window);
        Assert.Equal(variant == "at-expiry" ? RollbackStatus.Expired :
            eligible ? RollbackStatus.Current : RollbackStatus.Unverified, review.Rollback);
        Assert.Equal(eligible, review.TimingAndRollbackReady);
    }
}
