using ArchLucid.Application.Analysis;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

/// <summary>Read-only plan preconditions. A passing result is not an approval or an execution grant.</summary>
public static class OperationalPlanPreflight
{
    public const string Version = "FND122-operational-preflight-v1";
    private const int MaxStages = 12;
    private const int MaxSteps = 64;
    private const int MaxServices = 16;

    public enum EvidenceKind { Dependencies, ModeledImpact, OwnerConstraints, OperatingConditions, Checkpoint, Recovery }
    public enum EvidenceState { Established, Missing, Contradictory, Failed }
    public enum RecoveryKind { Rollback, CompensatingRecovery }
    public enum State { CandidateAdvice, ReadyForHumanReview }

    public sealed record Step(string Id, Guid InstanceId, Guid FindingId, Guid PatternVersionId,
        Guid ResourceId, IReadOnlyList<string> Prerequisites);
    public sealed record Checkpoint(string ValidationProcedureSha256, string AdvanceCondition, string StopCondition);
    public sealed record Recovery(RecoveryKind Kind, string ProcedureSha256, string ActivationCondition, int MaximumRecoverySeconds);
    public sealed record Stage(string Id, OperationalPolicyWindow Window, IReadOnlyList<Step> Steps, Checkpoint Checkpoint, Recovery Recovery);

    public sealed record Plan(Guid Id, ProjectSnapshotScopeKey Scope, string Environment, string PreparedByActorKey,
        OperationalDependencySnapshot DependencySource, IReadOnlyList<string> AffectedServiceIds, IReadOnlyList<Stage> Stages);

    /// <summary>Reviewed evidence for this exact ordered plan. A null stage means whole-plan evidence.</summary>
    public sealed record Receipt(EvidenceKind Kind, string? StageId, ProjectSnapshotScopeKey Scope, string PlanSha256,
        string EvidenceSha256, DateTimeOffset ObservedUtc, DateTimeOffset ExpiresUtc, EvidenceState State);

    /// <summary>Per-stage continuity and conservative planning facts from an independently reviewed source.</summary>
    public sealed record StageAssessment(string StageId, OperationalContinuityContext Context, PinnedOperationalSafetyPolicy Policy,
        OperationalContinuityScenarioResult? Scenario, bool CoverageComplete, OperationalSafetyPlanningFacts Facts);

    public sealed record Dossier(Plan Plan, IReadOnlyList<Receipt> Receipts, IReadOnlyList<StageAssessment> Assessments);

    /// <summary>Resolved from authoritative current state, never derived from untrusted request content at the review boundary.</summary>
    public sealed record AuthorityPin(Guid PlanId, ProjectSnapshotScopeKey Scope, string PlanSha256, string DossierSha256);

    public sealed record Issue(string Code, string? StageId = null, string? ServiceId = null, string? RequiredDiscovery = null);
    public sealed record Advisory(State State, AuthorityPin? Pin, DateTimeOffset? ReviewBeforeUtc, IReadOnlyList<Issue> Issues,
        IReadOnlyList<OperationalSafetyRuleResult> Preferences)
    {
        public bool AuthorizesExecution => false;
    }

    public static string? DescribePlan(Plan plan) => ValidatePlan(plan) ? PlanDigest(plan) : null;

    /// <summary>Only for evidence custodians establishing an approved current snapshot, not for self-authorizing callers.</summary>
    public static AuthorityPin? PinReviewedDossier(Dossier dossier)
    {
        ArgumentNullException.ThrowIfNull(dossier);
        return Capture(dossier)?.Pin;
    }

    public static Advisory Evaluate(AuthorityPin expected, Dossier dossier, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(dossier);

        if (Capture(dossier) is not { } capture || capture.Pin != expected)
            return new(State.CandidateAdvice, null, null,
                [new("current_scope_plan_or_dossier_pin_mismatch", RequiredDiscovery: "Resolve the current authorized plan and dossier.")], []);

        dossier = capture.Dossier;
        var actual = capture.Pin;
        var plan = dossier.Plan;
        var reviewBefore = plan.Stages[0].Window.FromUtc;
        List<Issue> issues = [];
        List<OperationalSafetyRuleResult> preferences = [];
        if (now >= reviewBefore)
            issues.Add(new("planned_window_started", RequiredDiscovery: "Replan in a future approved window."));

        var receipts = dossier.Receipts.GroupBy(row => (row.Kind, row.StageId)).ToDictionary(group => group.Key, group => group.ToArray());
        bool Review(EvidenceKind kind, string? stageId)
        {
            if (!receipts.TryGetValue((kind, stageId), out var rows))
            {
                issues.Add(new("required_" + Code(kind) + "_evidence_missing", stageId,
                    RequiredDiscovery: "Obtain current independently reviewed " + Code(kind) + " evidence."));
                return false;
            }
            if (rows.Length != 1 || rows[0].State == EvidenceState.Contradictory)
            {
                issues.Add(new("contradictory_" + Code(kind) + "_evidence", stageId,
                    RequiredDiscovery: "Resolve the conflicting evidence before review."));
                return false;
            }
            var row = rows[0];
            if (row.Scope != plan.Scope || row.PlanSha256 != actual.PlanSha256)
            {
                issues.Add(new("foreign_" + Code(kind) + "_evidence", stageId,
                    RequiredDiscovery: "Obtain evidence for this scope, snapshot and exact plan."));
                return false;
            }
            if (row.ObservedUtc > now || row.ExpiresUtc <= now)
            {
                issues.Add(new("stale_or_future_" + Code(kind) + "_evidence", stageId,
                    RequiredDiscovery: "Revalidate the evidence against current operating conditions."));
                return false;
            }
            if (row.State != EvidenceState.Established)
            {
                issues.Add(new(Code(kind) + "_evidence_not_established", stageId,
                    RequiredDiscovery: "Supply verified evidence or revise the plan."));
                return false;
            }

            if (row.ExpiresUtc < reviewBefore)
                reviewBefore = row.ExpiresUtc;
            return true;
        }

        _ = Review(EvidenceKind.Dependencies, null);
        _ = Review(EvidenceKind.ModeledImpact, null);
        _ = Review(EvidenceKind.OwnerConstraints, null);
        _ = Review(EvidenceKind.OperatingConditions, null);

        var assessment = dossier.Assessments.GroupBy(row => (row.StageId, row.Context.ServiceId))
            .ToDictionary(group => group.Key, group => group.ToArray());
        OperationalDependencyScope scope = new(plan.Scope.TenantId, plan.Scope.WorkspaceId, plan.Scope.ProjectId);

        foreach (var stage in plan.Stages)
        {
            _ = Review(EvidenceKind.Checkpoint, stage.Id);
            bool recoveryEstablished = Review(EvidenceKind.Recovery, stage.Id);
            foreach (string service in plan.AffectedServiceIds)
            {
                if (!assessment.TryGetValue((stage.Id, service), out var rows) || rows.Length != 1)
                {
                    issues.Add(new("stage_service_assessment_missing_or_ambiguous", stage.Id, service,
                        "Review this service's impact and effective policy for this stage."));
                    continue;
                }

                var row = rows[0];
                if (row.Context.Scope != scope || row.Context.Source != plan.DependencySource || row.Context.Environment != plan.Environment
                    || row.Context.FromUtc.Offset != TimeSpan.Zero || row.Context.ToUtc.Offset != TimeSpan.Zero
                    || row.Context.FromUtc >= row.Context.ToUtc || row.Context.ToUtc > now
                    || !OperationalSafetyPolicyRules.Matches(row.Policy, row.Context) || row.Policy.UnavailableReason is not null)
                {
                    issues.Add(new("stage_scope_source_or_policy_mismatch", stage.Id, service,
                        "Resolve the effective policy for the exact service, environment and dependency snapshot."));
                    continue;
                }

                if (!row.CoverageComplete || row.Scenario is null || row.Scenario.MinimumNewCriticalOutages < 0
                    || row.Scenario.MaximumNewCriticalOutages < row.Scenario.MinimumNewCriticalOutages
                    || row.Scenario.MaximumNewCriticalOutages > row.Scenario.Services.Count
                    || row.Scenario.Services.Count != plan.AffectedServiceIds.Count
                    || row.Scenario.Services.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count()
                        != row.Scenario.Services.Count
                    || !plan.AffectedServiceIds.All(id => row.Scenario.Services.Any(x => x.Id == id)))
                {
                    issues.Add(new("complete_stage_impact_not_established", stage.Id, service,
                        "Reconcile all affected services and unknown dependencies before safety review."));
                    continue;
                }

                var facts = row.Facts with
                {
                    ProposedWindow = stage.Window,
                    VerifiedRollbackReadiness = recoveryEstablished,
                };
                var outcome = OperationalSafetyPolicyEvaluator.Evaluate(row.Policy, row.Context, row.Scenario, row.CoverageComplete, facts);
                if (outcome.Verdict != OperationalSafetyVerdict.WithinModeledConstraints)
                    issues.Add(new("effective_policy_not_satisfied", stage.Id, service));
                foreach (var rule in outcome.Rules)
                {
                    if (rule.HardConstraint && rule.State is OperationalSafetyRuleState.Unknown or OperationalSafetyRuleState.Violated)
                        issues.Add(new(rule.Rule + (rule.State == OperationalSafetyRuleState.Unknown ? "_unknown" : "_violated"),
                            stage.Id, service, rule.Reason));
                    else if (!rule.HardConstraint)
                        preferences.Add(rule);
                }
            }
        }

        return new(issues.Count == 0 ? State.ReadyForHumanReview : State.CandidateAdvice, actual,
            issues.Count == 0 ? reviewBefore : null, issues.AsReadOnly(), preferences.AsReadOnly());
    }

    internal sealed record CapturedDossier(AuthorityPin Pin, Dossier Dossier);

    internal static CapturedDossier? Capture(Dossier dossier)
    {
        if (!ValidatePlan(dossier.Plan) || !Rows(dossier.Receipts, 4 + MaxStages * 4)
            || !Rows(dossier.Assessments, MaxStages * MaxServices * 2))
            return null;

        var plan = dossier.Plan;
        var stages = plan.Stages.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var row in dossier.Receipts)
        {
            if (!Enum.IsDefined(row.Kind) || !Enum.IsDefined(row.State) || row.Scope is null || !Hash(row.PlanSha256)
                || !Hash(row.EvidenceSha256) || row.ObservedUtc.Offset != TimeSpan.Zero || row.ExpiresUtc.Offset != TimeSpan.Zero
                || row.ObservedUtc >= row.ExpiresUtc
                || ((row.Kind is EvidenceKind.Checkpoint or EvidenceKind.Recovery) ? !stages.Contains(row.StageId ?? "") : row.StageId is not null))
                return null;
        }
        foreach (var row in dossier.Assessments)
        {
            if (!stages.Contains(row.StageId) || row.Context is not { Source: not null } context
                || !plan.AffectedServiceIds.Contains(context.ServiceId, StringComparer.Ordinal)
                || !Token(context.Environment, 128) || !Token(context.Source.SourceVersion, 256)
                || row.Policy is not { Effective: { } policy } || !Rows(row.Policy.Sources, 8)
                || row.Policy.Sources.Any(x => !Token(x, 1_024)) || !Token(row.Policy.Pin, 128)
                || row.Policy.UnavailableReason?.Length > 256 || !Rows(policy.ChangeFreezes ?? [], 8)
                || !Rows(policy.MaintenanceWindows ?? [], 8) || row.Facts is null
                || (row.Scenario is { } scenario && (!Rows(scenario.Services, 128) || !Rows(scenario.Changes, 64)
                    || scenario.Services.Any(x => !OperationalSafetyPolicyRules.IsValidServiceId(x.Id) || x.Label?.Length > 2_048
                        || x.Change.CustomValue?.Length > 256 || x.Criticality.CustomValue?.Length > 256
                        || x.Before.CustomValue?.Length > 256 || x.After.CustomValue?.Length > 256 || x.BaselineEvidenceId?.Length > 2_048)
                    || scenario.Changes.Any(x => x.DependentId?.Length > 2_048 || x.RelationshipRecordId?.Length > 2_048
                        || x.ControlId?.Length > 2_048) || scenario.CriticalOutageObjective.CustomValue?.Length > 2_048
                    || scenario.RecoveryObjective.CustomValue?.Length > 2_048)))
                return null;
        }

        plan = plan with
        {
            AffectedServiceIds = Freeze(plan.AffectedServiceIds),
            Stages = Freeze(plan.Stages.Select(stage => stage with
            {
                Steps = Freeze(stage.Steps.Select(step => step with { Prerequisites = Freeze(step.Prerequisites) })),
            })),
        };
        dossier = dossier with
        {
            Plan = plan,
            Receipts = Freeze(dossier.Receipts),
            Assessments = Freeze(dossier.Assessments.Select(row => row with
            {
                Policy = row.Policy with
                {
                    Sources = Freeze(row.Policy.Sources),
                    Effective = row.Policy.Effective with
                    {
                        MaintenanceWindows = row.Policy.Effective.MaintenanceWindows is { } permitted ? Freeze(permitted) : null,
                        ChangeFreezes = row.Policy.Effective.ChangeFreezes is { } frozen ? Freeze(frozen) : null,
                    },
                },
                Scenario = row.Scenario is { } scenario ? scenario with
                {
                    Services = Freeze(scenario.Services),
                    Changes = Freeze(scenario.Changes),
                } : null,
            })),
        };
        string planHash = PlanDigest(plan);
        return new(new(plan.Id, plan.Scope, planHash, AnalysisDependencyFingerprint.Digest(new { Version, Plan = planHash,
            Receipts = dossier.Receipts, Assessments = dossier.Assessments })), dossier);
    }

    private static bool ValidatePlan(Plan? plan)
    {
        if (plan is not { Scope: not null, DependencySource: not null } || plan.Id == Guid.Empty
            || !Token(plan.Environment, 128) || !Token(plan.PreparedByActorKey, 256)
            || plan.DependencySource.SnapshotId == Guid.Empty || !Enum.IsDefined(plan.DependencySource.Source)
            || !Token(plan.DependencySource.SourceVersion, 256)
            || !Rows(plan.AffectedServiceIds, MaxServices) || plan.AffectedServiceIds.Count == 0
            || !plan.AffectedServiceIds.All(OperationalSafetyPolicyRules.IsValidServiceId)
            || plan.AffectedServiceIds.Distinct(StringComparer.Ordinal).Count() != plan.AffectedServiceIds.Count
            || !Rows(plan.Stages, MaxStages) || plan.Stages.Count == 0)
            return false;

        HashSet<string> stageIds = new(StringComparer.Ordinal);
        HashSet<string> priorSteps = new(StringComparer.Ordinal);
        HashSet<Guid> instanceIds = [];
        DateTimeOffset? previousEnd = null;
        foreach (var stage in plan.Stages)
        {
            if (!Token(stage.Id, 128) || !stageIds.Add(stage.Id) || !OperationalSafetyPolicyRules.IsValidWindow(stage.Window)
                || previousEnd > stage.Window.FromUtc || stage.Checkpoint is not { } checkpoint || stage.Recovery is not { } recovery
                || !Hash(checkpoint.ValidationProcedureSha256) || !Token(checkpoint.AdvanceCondition, 1_024)
                || !Token(checkpoint.StopCondition, 1_024) || string.Equals(checkpoint.AdvanceCondition, checkpoint.StopCondition, StringComparison.Ordinal)
                || !Enum.IsDefined(recovery.Kind) || !Hash(recovery.ProcedureSha256) || !Token(recovery.ActivationCondition, 1_024)
                || recovery.MaximumRecoverySeconds <= 0 || !Rows(stage.Steps, MaxSteps))
                return false;
            previousEnd = stage.Window.ToUtc;
            foreach (var step in stage.Steps)
            {
                if (!Token(step.Id, 128) || step.InstanceId == Guid.Empty || step.FindingId == Guid.Empty
                    || step.PatternVersionId == Guid.Empty || step.ResourceId == Guid.Empty || !instanceIds.Add(step.InstanceId)
                    || !Rows(step.Prerequisites, MaxSteps) || step.Prerequisites.Distinct(StringComparer.Ordinal).Count() != step.Prerequisites.Count
                    || !step.Prerequisites.All(priorSteps.Contains) || !priorSteps.Add(step.Id) || priorSteps.Count > MaxSteps)
                    return false;
            }
        }

        return priorSteps.Count > 0;
    }

    private static string PlanDigest(Plan plan) => AnalysisDependencyFingerprint.Digest(new { Version, Plan = plan });
    private static string Code(EvidenceKind kind) => kind.ToString().ToLowerInvariant();
    internal static bool Hash(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigit);
    internal static bool Token(string? value, int max) => value is { Length: > 0 } && value.Length <= max
        && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);
    private static IReadOnlyList<T> Freeze<T>(IEnumerable<T> rows) => Array.AsReadOnly(rows.ToArray());
    private static bool Rows<T>(IReadOnlyList<T> rows, int max) => rows is not null && rows.Count <= max && rows.All(x => x is not null);
}
