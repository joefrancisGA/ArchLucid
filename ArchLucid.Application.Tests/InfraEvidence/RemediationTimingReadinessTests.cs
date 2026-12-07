using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingReadiness;
using static ArchLucid.Application.Tests.InfraEvidence.OperationalPlanTestFixture;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RemediationTimingReadinessTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 21, 0, 0, TimeSpan.Zero);
    private const string Plan = "Update the scoped setting during an approved window.";
    private readonly ActionScope _scope = new(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Complete_preflight_recovery_cannot_alone_establish_timing_and_rollback_ready()
    {
        var dossier = Build();
        Assert.Equal(OperationalPlanPreflight.State.ReadyForHumanReview, OperationalPlanPreflight.Evaluate(
            Assert.IsType<OperationalPlanPreflight.AuthorityPin>(OperationalPlanPreflight.PinReviewedDossier(dossier)),
            dossier, Now).State);
        var step = dossier.Plan.Stages[0].Steps[0];
        var scope = new ActionScope(dossier.Plan.Scope.Project, step.InstanceId, step.ResourceId, step.PatternVersionId);
        Review review = Evaluate(scope, Plan, Now, null, null);
        Assert.False(review.TimingAndRollbackReady);
        Assert.True(OperationalPlanTimingRollbackHonesty.RecoveryReceiptEstablishedButExecutionNotReady(
            true, review.TimingAndRollbackReady));
    }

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

    [Fact]
    public async Task Scoped_rehearsal_expiring_during_the_authority_read_keeps_the_recommendation_without_readiness()
    {
        using CancellationTokenSource cancellation = new();
        var clock = new ControlledClock(Start.AddMinutes(4));
        var expires = Start.AddMinutes(5);
        var approved = new ApprovedWindow(_scope, Guid.NewGuid(), Start, Start.AddHours(1));
        var receipt = new RollbackReceipt(_scope, Guid.NewGuid(), Start.AddMinutes(-1), expires);

        var atReview = await ReadReviewAsync(_scope, Plan, clock, new Reader((scope, token) =>
        {
            Assert.Equal(_scope, scope);
            Assert.Equal(cancellation.Token, token);
            return new(approved, receipt);
        }), cancellation.Token);
        Assert.True(atReview.TimingAndRollbackReady);

        var afterRead = await ReadReviewAsync(_scope, Plan, clock, new Reader((scope, token) =>
        {
            Assert.Equal(_scope, scope);
            Assert.Equal(cancellation.Token, token);
            clock.Now = expires;
            return new(approved, receipt);
        }), cancellation.Token);

        Assert.Equal(Plan, afterRead.Recommendation);
        Assert.Equal(WindowStatus.Open, afterRead.Window);
        Assert.Equal(RollbackStatus.Expired, afterRead.Rollback);
        Assert.False(afterRead.TimingAndRollbackReady);

        var borrowed = await ReadReviewAsync(_scope, Plan, clock, new Reader((_, _) =>
            new(approved, receipt with
            {
                Scope = _scope with { PatternVersionId = Guid.NewGuid() },
                ExpiresAt = expires.AddHours(1),
            })), cancellation.Token);
        Assert.Equal(Plan, borrowed.Recommendation);
        Assert.Equal(RollbackStatus.Unverified, borrowed.Rollback);
        Assert.False(borrowed.TimingAndRollbackReady);
    }

    private sealed class ControlledClock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Reader(Func<ActionScope, CancellationToken, ScopedEvidence?> read) : IEvidenceReader
    {
        public Task<ScopedEvidence?> ReadAsync(ActionScope scope, CancellationToken cancellationToken) =>
            Task.FromResult(read(scope, cancellationToken));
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
