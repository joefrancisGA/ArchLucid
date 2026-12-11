namespace ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

/// <summary>FND-224 — read-only pre-change security consequence projection for one pinned plan revision.</summary>
public static class PreChangeSecurityConsequenceCard
{
    public const string StatusReady = "ready";
    public const string StatusStalePlan = "stale-plan-revision";
    public const string StatusForeignScope = "foreign-scope";
    public const string StatusIncompleteModel = "incomplete-model";
    public const string VerificationNotYet = "not-yet-verified";
    public const string VerificationForecastDiscrepancy = "forecast-discrepancy";
    public const string VerificationAligned = "verified-aligned";

    public sealed record PlanBinding(
        string BaselineCaptureId,
        string PlanActionId,
        string PlanRevisionId,
        string EvaluatedScopeId);

    public sealed record ModeledPath(string PathId, string SeverityRank);

    public sealed record PathOutcome(string PathId, string Effect, string Rationale, IReadOnlyList<string> EvidenceRefs);

    public sealed record DependencyEffect(string DependencyId, string Effect, string Rationale);

    public sealed record VerificationSlice(
        string State,
        string? ReportingLine,
        bool ForecastPreserved);

    public sealed record View(
        PlanBinding Binding,
        string Status,
        IReadOnlyList<PathOutcome> PathOutcomes,
        IReadOnlyList<DependencyEffect> Dependencies,
        IReadOnlyList<string> MaterialUnknowns,
        IReadOnlyList<string> PostChangeVerificationSteps,
        VerificationSlice Verification,
        bool AuthorizesApproval,
        IReadOnlyList<string> Limitations);

    public static View Build(
        PlanBinding binding,
        string authorizedScopeId,
        IReadOnlyList<ModeledPath> baselinePaths,
        IReadOnlyList<ModeledPath> plannedPathsAfterChange,
        IReadOnlyList<string> approvedDependencyIds,
        bool modelComplete = true,
        VerificationSlice? verification = null)
    {
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentNullException.ThrowIfNull(baselinePaths);
        ArgumentNullException.ThrowIfNull(plannedPathsAfterChange);
        ArgumentNullException.ThrowIfNull(approvedDependencyIds);

        if (!string.Equals(binding.EvaluatedScopeId, authorizedScopeId, StringComparison.Ordinal))
        {
            return ForeignScope(binding);
        }

        if (!modelComplete)
        {
            return Incomplete(binding, "Modeled consequence preview is incomplete for the pinned plan revision.");
        }

        Dictionary<string, ModeledPath> baseline = baselinePaths.ToDictionary(path => path.PathId, StringComparer.Ordinal);
        Dictionary<string, ModeledPath> planned = plannedPathsAfterChange.ToDictionary(path => path.PathId, StringComparer.Ordinal);
        HashSet<string> allPaths = new(baseline.Keys, StringComparer.Ordinal);
        allPaths.UnionWith(planned.Keys);

        List<PathOutcome> outcomes = [];
        List<string> unknowns = [];

        foreach (string pathId in allPaths.Order(StringComparer.Ordinal))
        {
            bool had = baseline.ContainsKey(pathId);
            bool willHave = planned.ContainsKey(pathId);

            if (had && !willHave)
            {
                outcomes.Add(new(pathId, "modeled-exposure-removed",
                    "Plan removes modeled exposure for this path.",
                    [$"baseline:{binding.BaselineCaptureId}", $"plan:{binding.PlanRevisionId}"]));
                continue;
            }

            if (!had && willHave)
            {
                outcomes.Add(new(pathId, "modeled-exposure-introduced",
                    "Plan introduces a newly modeled exposure.",
                    [$"plan:{binding.PlanRevisionId}"]));
                continue;
            }

            if (had && willHave)
            {
                outcomes.Add(new(pathId, "modeled-exposure-remains",
                    "Plan leaves modeled exposure present on this path.",
                    [$"baseline:{binding.BaselineCaptureId}", $"plan:{binding.PlanRevisionId}"]));
            }
        }

        List<DependencyEffect> dependencies = [];
        foreach (string dependencyId in approvedDependencyIds.Order(StringComparer.Ordinal))
        {
            dependencies.Add(new(dependencyId, "effect-unknown",
                "Approved dependency is in scope but post-change effect is not modeled in this slice."));
            unknowns.Add($"Dependency {dependencyId} effect is unknown.");
        }

        VerificationSlice verificationSlice = verification ?? new(VerificationNotYet, null, true);
        List<string> verificationSteps =
        [
            "Re-run scoped ingress verification after change under FND-008 semantics.",
            "Compare forecast paths separately from verified residual exposure.",
        ];

        return new(
            binding,
            StatusReady,
            outcomes,
            dependencies,
            unknowns,
            verificationSteps,
            verificationSlice,
            AuthorizesApproval: false,
            Limitations: ["Forecast only; does not authorize approval or execution."]);
    }

    public static View InvalidateForRevisionChange(PlanBinding current, PlanBinding? previousBinding, View? previousForecast)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (previousBinding is null || previousForecast is null)
            return BuildStale(current, "No prior forecast is bound to this plan revision.");

        if (!string.Equals(previousBinding.PlanRevisionId, current.PlanRevisionId, StringComparison.Ordinal))
        {
            return BuildStale(current, "Plan revision changed; the prior forecast is invalid.");
        }

        return previousForecast;
    }

    public static VerificationSlice DescribeVerification(
        bool runtimeResultAvailable,
        bool changeVerified,
        bool? residualExposurePresent,
        bool residualCheckInconclusive,
        bool contradictsForecast)
    {
        if (!runtimeResultAvailable)
            return new(VerificationNotYet, null, true);

        string line = PostureResidualExposureReporting.Describe(changeVerified, residualExposurePresent, residualCheckInconclusive);

        if (contradictsForecast)
            return new(VerificationForecastDiscrepancy, line, true);

        return new(VerificationAligned, line, true);
    }

    private static View ForeignScope(PlanBinding binding) =>
        new(binding, StatusForeignScope, [], [], ["Evaluated scope does not match authorized receipt scope."], [],
            new(VerificationNotYet, null, true), false,
            ["Foreign-scope plan bindings cannot produce a consequence card."]);

    private static View Incomplete(PlanBinding binding, string limitation) =>
        new(binding, StatusIncompleteModel, [], [], [limitation], [], new(VerificationNotYet, null, true), false,
            [limitation, "Incomplete models cannot inherit an earlier safe-looking forecast."]);

    private static View BuildStale(PlanBinding binding, string limitation) =>
        new(binding, StatusStalePlan, [], [], [limitation], [], new(VerificationNotYet, null, true), false,
            [limitation]);
}