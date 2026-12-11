using static ArchLucid.Core.InfraEvidence.PostureObservationComparability;

namespace ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

/// <summary>FND-221 — risk versus visibility attribution between two comparable posture specimens.</summary>
public static class PostureRiskVisibilityPairReport
{
    public const string ChangeModeledExposureAdded = "modeled-exposure-added";
    public const string ChangeModeledExposureRemoved = "modeled-exposure-removed";
    public const string ChangeCoverageOrVisibility = "coverage-or-visibility-changed";
    public const string ChangeUnresolved = "change-unresolved";
    public const string InventoryEntered = "inventory-entered";
    public const string InventoryLeft = "inventory-left";
    public const string NetZeroOffset = "net-zero-offset";

    public sealed record AssetChange(
        string AssetId,
        string ChangeKind,
        string Summary,
        IReadOnlyList<string> BeforePaths,
        IReadOnlyList<string> AfterPaths,
        string? Attribution);

    public sealed record View(
        string PairClass,
        string IngressScenarioId,
        bool ComparisonShown,
        string PlainLanguageSummary,
        IReadOnlyList<AssetChange> ContinuingAssetChanges,
        IReadOnlyList<AssetChange> EnteringInventory,
        IReadOnlyList<AssetChange> LeavingInventory,
        string? Limitation,
        string BeforeCapture,
        string AfterCapture,
        DateTime? BeforeObservedUtc,
        DateTime? AfterObservedUtc);

    public static View Build(Specimen before, Specimen after, string ingressScenarioId = SecureNowPublicLoadBalancerIngressScenario.ScenarioId)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        string pairClass = ClassifyPair(before, after);
        DateTime? beforeUtc = before.EffectiveUtc;
        DateTime? afterUtc = after.EffectiveUtc;

        if (!before.Complete || !after.Complete)
        {
            return Withheld("latest-coverage-incomplete", ingressScenarioId, before, after, beforeUtc, afterUtc,
                "The latest observation is incomplete. It is shown and does not support an improvement claim.");
        }

        if (!string.Equals(pairClass, "comparison_eligible", StringComparison.Ordinal))
        {
            return Withheld(pairClass, ingressScenarioId, before, after, beforeUtc, afterUtc,
                "The available evidence does not support an ingress-scoped risk versus visibility comparison.");
        }

        Dictionary<string, HashSet<string>> beforeAssets = PathsByAsset(before, ingressScenarioId);
        Dictionary<string, HashSet<string>> afterAssets = PathsByAsset(after, ingressScenarioId);
        HashSet<string> allAssets = new(beforeAssets.Keys, StringComparer.Ordinal);
        allAssets.UnionWith(afterAssets.Keys);

        List<AssetChange> continuing = [];
        List<AssetChange> entering = [];
        List<AssetChange> leaving = [];

        foreach (string assetId in allAssets.Order(StringComparer.Ordinal))
        {
            bool had = beforeAssets.TryGetValue(assetId, out HashSet<string>? beforePaths);
            bool has = afterAssets.TryGetValue(assetId, out HashSet<string>? afterPaths);
            beforePaths ??= [];
            afterPaths ??= [];

            if (!had && has)
            {
                entering.Add(new(assetId, InventoryEntered,
                    "Asset entered the monitored inventory with modeled ingress exposure.",
                    [], Sorted(afterPaths), ChangeModeledExposureAdded));
                continue;
            }

            if (had && !has)
            {
                leaving.Add(new(assetId, InventoryLeft,
                    "Asset left the monitored inventory or ingress exposure is no longer modeled in scope.",
                    Sorted(beforePaths), [], ChangeModeledExposureRemoved));
                continue;
            }

            if (!had || !has)
                continue;

            AssetChange? change = ClassifyContinuing(assetId, beforePaths, afterPaths);
            if (change is not null)
                continuing.Add(change);
        }

        int added = continuing.Count(c => c.ChangeKind == ChangeModeledExposureAdded) + entering.Count;
        int removed = continuing.Count(c => c.ChangeKind == ChangeModeledExposureRemoved) + leaving.Count;
        string summary = Summarize(added, removed, continuing, entering, leaving);

        return new(pairClass, ingressScenarioId, true, summary, continuing, entering, leaving,
            null, before.Capture, after.Capture, beforeUtc, afterUtc);
    }

    private static View Withheld(string pairClass, string ingressScenarioId, Specimen before, Specimen after,
        DateTime? beforeUtc, DateTime? afterUtc, string limitation) =>
        new(pairClass, ingressScenarioId, false,
            "Change counts distinguish risk from visibility only when the paired observations are comparable and complete.",
            [], [], [], limitation, before.Capture, after.Capture, beforeUtc, afterUtc);

    private static AssetChange? ClassifyContinuing(string assetId, HashSet<string> beforePaths, HashSet<string> afterPaths)
    {
        if (beforePaths.SetEquals(afterPaths))
            return null;

        string[] before = Sorted(beforePaths);
        string[] after = Sorted(afterPaths);
        bool pathsAdded = afterPaths.Except(beforePaths).Any();
        bool pathsRemoved = beforePaths.Except(afterPaths).Any();

        if (pathsAdded && !pathsRemoved)
        {
            return new(assetId, ChangeModeledExposureAdded,
                "Modeled public load-balancer ingress exposure increased on a continuing asset.",
                before, after, ChangeModeledExposureAdded);
        }

        if (pathsRemoved && !pathsAdded)
        {
            return new(assetId, ChangeModeledExposureRemoved,
                "Modeled ingress exposure was removed on a continuing asset within the reviewed scope.",
                before, after, ChangeModeledExposureRemoved);
        }

        if (pathsAdded && pathsRemoved)
        {
            return new(assetId, NetZeroOffset,
                "One ingress path was added and another removed on the same asset. Net exposure may be unchanged.",
                before, after, ChangeUnresolved);
        }

        return new(assetId, ChangeUnresolved,
            "Property or path evidence changed, but the cause of any exposure delta is unresolved.",
            before, after, null);
    }

    private static string Summarize(int added, int removed, IReadOnlyList<AssetChange> continuing,
        IReadOnlyList<AssetChange> entering, IReadOnlyList<AssetChange> leaving)
    {
        if (added == 0 && removed == 0)
            return "No ingress-scoped modeled exposure change was attributed on continuing assets.";

        if (added > 0 && removed > 0 && added == removed)
            return $"Net ingress exposure count is unchanged ({added} added and {removed} removed in scope).";

        List<string> parts = [];
        if (entering.Count > 0)
            parts.Add($"{entering.Count} asset(s) entered inventory with modeled ingress.");
        if (leaving.Count > 0)
            parts.Add($"{leaving.Count} asset(s) left inventory or dropped from scope.");
        if (continuing.Any(c => c.ChangeKind == ChangeModeledExposureAdded))
            parts.Add("Continuing assets gained supported modeled ingress paths.");
        if (continuing.Any(c => c.ChangeKind == ChangeModeledExposureRemoved))
            parts.Add("Continuing assets lost modeled ingress paths within scope.");
        if (continuing.Any(c => c.ChangeKind == ChangeCoverageOrVisibility))
            parts.Add("Some changes reflect coverage or visibility, not verified risk reduction.");

        return string.Join(" ", parts);
    }

    private static Dictionary<string, HashSet<string>> PathsByAsset(Specimen observation, string ingressScenarioId)
    {
        Dictionary<string, HashSet<string>> map = new(StringComparer.Ordinal);
        foreach (PostureObservationComparability.Support support in observation.ResolvedSupports)
        {
            if (!string.Equals(support.Scenario, ingressScenarioId, StringComparison.Ordinal))
                continue;

            if (!map.TryGetValue(support.Asset, out HashSet<string>? paths))
                map[support.Asset] = paths = new HashSet<string>(StringComparer.Ordinal);

            paths.Add(support.Path);
        }

        return map;
    }

    private static string[] Sorted(IEnumerable<string> paths) => paths.Order(StringComparer.Ordinal).ToArray();
}