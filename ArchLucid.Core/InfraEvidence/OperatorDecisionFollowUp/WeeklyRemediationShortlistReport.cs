namespace ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

/// <summary>FND-223 — read-only weekly remediation shortlist versus severity baseline under shared budgets.</summary>
public static class WeeklyRemediationShortlistReport
{
    public const string StatusFeasible = "feasible-advisory-bundle";
    public const string StatusSeverityBaseline = "severity-ordered-baseline";
    public const string StatusInsufficient = "insufficient-evidence";
    public const string StatusConflict = "dependency-or-window-conflict";

    public sealed record Action(
        string Id,
        int SeverityRank,
        int TeamMinutes,
        int DisruptionUnits,
        bool SharedControl,
        IReadOnlyList<string> Prerequisites,
        IReadOnlyList<string> CoveredPathIds,
        bool MaintenanceConflict);

    public sealed record Constraints(int TeamMinutesBudget, int DisruptionBudget, string ChangeWindowId);

    public sealed record Option(
        string Label,
        string Status,
        IReadOnlyList<string> ActionIds,
        int TeamMinutesUsed,
        int DisruptionUsed,
        int CoveredPathCount,
        string Summary,
        IReadOnlyList<string> DeferredActionIds,
        IReadOnlyList<string> Limitations);

    public sealed record View(
        Constraints Constraints,
        Option AdvisoryBundle,
        Option SeverityBaseline,
        bool ClaimsOptimality,
        IReadOnlyList<string> GlobalLimitations);

    public static View Compare(IReadOnlyList<Action> catalog, Constraints constraints, bool evidenceComplete = true)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(constraints);

        if (catalog.Count == 0 || constraints.TeamMinutesBudget <= 0 || constraints.DisruptionBudget <= 0)
        {
            Option empty = new("None", StatusInsufficient, [], 0, 0, 0,
                "Budgets or action catalog are missing.", [], ["Cannot rank actions without a pinned reviewed set."]);
            return new(constraints, empty, empty, false, empty.Limitations);
        }

        List<string> globalLimits = [];
        if (!evidenceComplete)
            globalLimits.Add("Evidence is incomplete; this comparison is illustrative only and does not claim optimality.");

        Option severity = BuildSeverityBaseline(catalog, constraints, globalLimits);
        Option advisory = BuildAdvisoryBundle(catalog, constraints, globalLimits);

        bool claimsOptimality = evidenceComplete && advisory.Status == StatusFeasible &&
            severity.Status != StatusInsufficient && advisory.Limitations.Count == 0;

        return new(constraints, advisory, severity, claimsOptimality, globalLimits);
    }

    private static Option BuildSeverityBaseline(IReadOnlyList<Action> catalog, Constraints constraints,
        IReadOnlyList<string> globalLimits)
    {
        List<Action> ordered = catalog.OrderByDescending(action => action.SeverityRank).ThenBy(action => action.Id, StringComparer.Ordinal).ToList();
        return Pack(ordered, constraints, StatusSeverityBaseline,
            "Highest-severity tickets first under the same team-minute and disruption budgets.", globalLimits);
    }

    private static Option BuildAdvisoryBundle(IReadOnlyList<Action> catalog, Constraints constraints,
        IReadOnlyList<string> globalLimits)
    {
        List<Action> ordered = catalog
            .OrderByDescending(action => action.SharedControl)
            .ThenByDescending(action => action.CoveredPathIds.Count)
            .ThenByDescending(action => action.SeverityRank)
            .ThenBy(action => action.Id, StringComparer.Ordinal)
            .ToList();

        return Pack(ordered, constraints, StatusFeasible,
            "Advisory bundle prefers shared-control actions that cover more reviewed paths within the same budgets.",
            globalLimits);
    }

    private static Option Pack(IReadOnlyList<Action> ordered, Constraints constraints, string status, string summary,
        IReadOnlyList<string> globalLimits)
    {
        int minutes = 0;
        int disruption = 0;
        HashSet<string> covered = new(StringComparer.Ordinal);
        List<string> selected = [];
        List<string> deferred = [];
        List<string> limits = [.. globalLimits];

        HashSet<string> selectedIds = new(StringComparer.Ordinal);

        foreach (Action action in ordered)
        {
            if (action.MaintenanceConflict)
            {
                deferred.Add(action.Id);
                limits.Add($"Action {action.Id} is deferred because of a maintenance or dependency conflict.");
                continue;
            }

            if (action.Prerequisites.Any(prerequisite => !selectedIds.Contains(prerequisite)))
            {
                deferred.Add(action.Id);
                continue;
            }

            if (minutes + action.TeamMinutes > constraints.TeamMinutesBudget
                || disruption + action.DisruptionUnits > constraints.DisruptionBudget)
            {
                deferred.Add(action.Id);
                continue;
            }

            minutes += action.TeamMinutes;
            disruption += action.DisruptionUnits;
            selected.Add(action.Id);
            selectedIds.Add(action.Id);
            foreach (string pathId in action.CoveredPathIds)
                covered.Add(pathId);
        }

        string label = status switch
        {
            StatusFeasible => "Advisory bundle",
            StatusSeverityBaseline => "Severity baseline",
            _ => "Unavailable",
        };

        if (selected.Count == 0)
            status = StatusInsufficient;

        return new(label, status, selected, minutes, disruption, covered.Count, summary, deferred, limits);
    }
}