using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingReadiness;
using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class OperationalPlanPreflightTests
{
    internal static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Complete_current_preflight_is_advice_for_review_not_approval()
    {
        var dossier = Build();
        var result = Check(dossier);
        Assert.Equal(State.ReadyForHumanReview, result.State);
        Assert.Empty(result.Issues);
        Assert.False(result.AuthorizesExecution);
        Assert.Equal(Now.AddMinutes(30), result.ReviewBeforeUtc);
    }

    [Fact]
    public void Scope_source_actor_operating_facts_and_exact_order_are_pinned()
    {
        var good = Build();
        var pin = Assert.IsType<AuthorityPin>(PinReviewedDossier(good));
        foreach (var changed in new[]
        {
            good with { Plan = good.Plan with { Scope = Build().Plan.Scope } },
            good with { Plan = good.Plan with { PreparedByActorKey = "different-owner" } },
            good with { Assessments = [good.Assessments[0] with { Facts = new(AvailableOperators: 3) }, good.Assessments[1]] },
            good with { Receipts = good.Receipts.Select(x => x.Kind == EvidenceKind.OperatingConditions
                ? x with { EvidenceSha256 = Digest('D') } : x).ToArray() },
        })
        {
            var recheck = Evaluate(pin, changed, Now);
            Assert.Equal(State.CandidateAdvice, recheck.State);
            Assert.Null(recheck.Pin);
            Assert.Contains(recheck.Issues, x => x.Code == "current_scope_plan_or_dossier_pin_mismatch");
        }
    }

    [Theory]
    [InlineData(EvidenceKind.Dependencies, "required_dependencies_evidence_missing")]
    [InlineData(EvidenceKind.ModeledImpact, "required_modeledimpact_evidence_missing")]
    [InlineData(EvidenceKind.OwnerConstraints, "required_ownerconstraints_evidence_missing")]
    [InlineData(EvidenceKind.OperatingConditions, "required_operatingconditions_evidence_missing")]
    [InlineData(EvidenceKind.Checkpoint, "required_checkpoint_evidence_missing")]
    [InlineData(EvidenceKind.Recovery, "required_recovery_evidence_missing")]
    public void Missing_independently_reviewed_precondition_is_not_implicitly_passed(EvidenceKind kind, string code)
    {
        var good = Build();
        var verdict = Check(good with { Receipts = good.Receipts.Where(x => x.Kind != kind).ToArray() });
        Assert.Equal(State.CandidateAdvice, verdict.State);
        Assert.Contains(verdict.Issues, issue => issue.Code == code && issue.RequiredDiscovery is not null);
    }

    [Fact]
    public void Expired_future_conflicting_and_cross_scope_evidence_blocks()
    {
        var good = Build();
        var root = good.Receipts[0];
        var remainder = good.Receipts.Skip(1).ToArray();
        var samples = new[]
        {
            (root with { ExpiresUtc = Now, ObservedUtc = Now.AddMinutes(-5) }, "stale_or_future_dependencies_evidence"),
            (root with { ObservedUtc = Now.AddMinutes(5) }, "stale_or_future_dependencies_evidence"),
            (root with { State = EvidenceState.Contradictory }, "contradictory_dependencies_evidence"),
            (root with { Scope = Build().Plan.Scope }, "foreign_dependencies_evidence"),
        };
        foreach (var (change, code) in samples)
        {
            var verdict = Check(good with { Receipts = [change, .. remainder] });
            Assert.Equal(State.CandidateAdvice, verdict.State);
            Assert.Contains(verdict.Issues, issue => issue.Code == code);
        }
        var conflict = Check(good with { Receipts = [.. good.Receipts, root] });
        Assert.Equal(State.CandidateAdvice, conflict.State);
        Assert.Contains(conflict.Issues, issue => issue.Code == "contradictory_dependencies_evidence");
    }

    [Fact]
    public void Later_prerequisite_and_overlapping_stage_are_invalid_before_evidence_review()
    {
        var good = Build();
        var first = good.Plan.Stages[0];
        var second = good.Plan.Stages[1];
        var invalid = new[]
        {
            good.Plan with { Stages = [first with { Steps = [first.Steps[0] with { Prerequisites = [second.Steps[0].Id] }] }, second] },
            good.Plan with { Stages = [first, second with { Window = second.Window with { FromUtc = first.Window.FromUtc } }] },
            good.Plan with { Stages = [first with { Checkpoint = first.Checkpoint with { StopCondition = first.Checkpoint.AdvanceCondition } }, second] },
        };
        foreach (var plan in invalid)
        {
            Assert.Null(DescribePlan(plan));
            Assert.Null(PinReviewedDossier(good with { Plan = plan }));
        }
    }

    [Fact]
    public void Later_stage_freeze_and_unknown_impacts_block_even_when_first_stage_is_clear()
    {
        var good = Build();
        var later = good.Assessments[1];
        var policy = OperationalSafetyPolicyRules.Resolve(later.Context.Scope, later.Context.ServiceId,
            new(Guid.NewGuid(), new(MaximumCriticalOutages: 1, ChangeFreezes: [good.Plan.Stages[1].Window],
                PreferReversibleChange: true)), null);
        var hard = Check(good with { Assessments = [good.Assessments[0], later with { Policy = policy }] });
        Assert.Equal(State.CandidateAdvice, hard.State);
        Assert.Contains(hard.Issues, x => x.Code == "change-window_violated" && x.StageId == good.Plan.Stages[1].Id);
        Assert.Contains(hard.Preferences, x => !x.HardConstraint && x.Rule == "prefer-reversible-change");

        var unknown = Check(good with { Assessments = [good.Assessments[0], later with { CoverageComplete = false }] });
        Assert.Contains(unknown.Issues, x => x.Code == "complete_stage_impact_not_established");
        var missing = Check(good with { Assessments = [good.Assessments[0]] });
        Assert.Contains(missing.Issues, x => x.Code == "stage_service_assessment_missing_or_ambiguous");
    }

    [Fact]
    public void Established_recovery_receipt_does_not_substitute_for_signed_rehearsal_timing_readiness()
    {
        var dossier = Build();
        var preflight = Check(dossier);
        Assert.Equal(State.ReadyForHumanReview, preflight.State);
        var stage = dossier.Plan.Stages[0];
        var step = stage.Steps[0];
        var project = dossier.Plan.Scope.Project;
        var scope = new ActionScope(project, step.InstanceId, step.ResourceId, step.PatternVersionId);
        const string recommendation = "Apply the frozen pattern during the approved window.";
        DateTimeOffset at = stage.Window.FromUtc.AddMinutes(5);
        Review withoutRehearsal = Evaluate(scope, recommendation, at, null, null);
        Assert.False(withoutRehearsal.TimingAndRollbackReady);
        Assert.True(OperationalPlanTimingRollbackHonesty.RecoveryReceiptMustNotAloneEstablishExecutionReadiness(
            true, withoutRehearsal.TimingAndRollbackReady));

        var approved = new ApprovedWindow(scope, Guid.NewGuid(), stage.Window.FromUtc, stage.Window.ToUtc);
        var receipt = new RollbackReceipt(scope, Guid.NewGuid(), at.AddMinutes(-2), at.AddMinutes(30));
        Review withRehearsal = Evaluate(scope, recommendation, at, approved, receipt);
        Assert.True(withRehearsal.TimingAndRollbackReady);
        Assert.False(OperationalPlanTimingRollbackHonesty.RecoveryReceiptMustNotAloneEstablishExecutionReadiness(
            true, withRehearsal.TimingAndRollbackReady));

        var assessment = dossier.Assessments[0];
        var facts = assessment.Facts with { ProposedWindow = stage.Window, VerifiedRollbackReadiness = true };
        var planning = OperationalSafetyPolicyEvaluator.Evaluate(
            assessment.Policy, assessment.Context, assessment.Scenario, assessment.CoverageComplete, facts);
        Assert.Contains(planning.Rules, rule => rule.Rule == "verified-rollback" && rule.State == OperationalSafetyRuleState.Satisfied);
    }

    [Fact]
    public void Compensating_recovery_requires_its_own_review_and_window_start_expires_readiness()
    {
        var good = Build();
        Assert.Equal(RecoveryKind.CompensatingRecovery, good.Plan.Stages[1].Recovery.Kind);
        var failed = good with { Receipts = good.Receipts.Select(x => x.Kind == EvidenceKind.Recovery && x.StageId == "finish"
            ? x with { State = EvidenceState.Failed } : x).ToArray() };
        Assert.Contains(Check(failed).Issues, x => x.Code == "recovery_evidence_not_established" && x.StageId == "finish");
        var whenStarted = Evaluate(PinReviewedDossier(good)!, good, good.Plan.Stages[0].Window.FromUtc);
        Assert.Contains(whenStarted.Issues, x => x.Code == "planned_window_started");
    }

    internal static Dossier Build()
    {
        var project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var snapshot = ProjectSnapshotScopeKey.Create(project, Guid.NewGuid());
        var first = new Step("step-one", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), []);
        var next = new Step("step-two", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ["step-one"]);
        var dependency = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, snapshot.SnapshotId, "graph-revision-v1", Now.AddHours(-1).UtcDateTime);
        var plan = new Plan(Guid.NewGuid(), snapshot, "production", "operator:requester", dependency, ["orders"],
            [new("start", new(Now.AddHours(1), Now.AddHours(2)), [first], new(Digest('A'), "independent health checks pass", "order errors exceed budget"),
                new(RecoveryKind.Rollback, Digest('B'), "stage starts harming orders", 600)),
             new("finish", new(Now.AddHours(2), Now.AddHours(3)), [next], new(Digest('A'), "independent health checks pass", "order errors exceed budget"),
                new(RecoveryKind.CompensatingRecovery, Digest('C'), "stage starts harming orders", 900))]);
        var context = new OperationalContinuityContext(new(project.TenantId, project.WorkspaceId, project.ProjectId), dependency,
            "orders", plan.Environment, Now.AddHours(-2), Now.AddHours(-1));
        var policy = OperationalSafetyPolicyRules.Resolve(context.Scope, context.ServiceId,
            new(Guid.NewGuid(), new(MaximumCriticalOutages: 1, RequireRollbackEvidence: true)), null);
        var scenario = new OperationalContinuityScenarioResult([], [new("orders", "Orders", "Critical", "available", "available",
            "unchanged", "known-inventory-evidence")], 0, 0, "no additional critical outage", "restore orders");
        var hash = DescribePlan(plan)!;
        Receipt ReceiptFor(EvidenceKind kind, string? stage = null) =>
            new(kind, stage, snapshot, hash, Digest('E'), Now.AddMinutes(-5), Now.AddMinutes(30), EvidenceState.Established);
        return new(plan, [ReceiptFor(EvidenceKind.Dependencies), ReceiptFor(EvidenceKind.ModeledImpact),
            ReceiptFor(EvidenceKind.OwnerConstraints), ReceiptFor(EvidenceKind.OperatingConditions), ReceiptFor(EvidenceKind.Checkpoint, "start"),
            ReceiptFor(EvidenceKind.Recovery, "start"), ReceiptFor(EvidenceKind.Checkpoint, "finish"), ReceiptFor(EvidenceKind.Recovery, "finish")],
            [new("start", context, policy, scenario, true, new()), new("finish", context, policy, scenario, true, new())]);
    }

    internal static string Digest(char token) => new(token, 64);
    private static OperationalPlanPreflight.Advisory Check(Dossier dossier) => Evaluate(Assert.IsType<AuthorityPin>(PinReviewedDossier(dossier)), dossier, Now);
}
