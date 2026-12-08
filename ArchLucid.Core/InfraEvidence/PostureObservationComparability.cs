using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Core.InfraEvidence;

/// <summary>Offline acceptance contract for paired posture observations. Does not produce deltas or scores.</summary>
public static class PostureObservationComparability
{
    public const string IntendedExposureScenario = "intended-exposure";
    public const string DefaultSeverity = "high";

    public sealed record Scope(
        string Tenant = "tenant-a",
        string Workspace = "workspace-a",
        string Project = "project-a",
        string Product = "SecureNow",
        string Boundary = "reviewed-boundary-v1");

    public sealed record Projection(
        string Score = "score-v1",
        string Policy = "policy-v1",
        string Identity = "identity-v1",
        string Criticality = "criticality-v1",
        string CoverageSemantics = "coverage-v1");

    public sealed record Support(string Scenario, string Asset, string Severity, string Path);

    public sealed record Specimen(
        string Capture,
        int EffectiveDay,
        string SealedPin,
        bool Complete = true,
        IReadOnlyList<Support>? Supports = null,
        Scope? Scope = null,
        Projection? Projection = null,
        DateTime? EffectiveUtc = null)
    {
        public Scope ResolvedScope => Scope ?? new Scope();
        public Projection ResolvedProjection => Projection ?? new Projection();
        public IReadOnlyList<Support> ResolvedSupports => Supports ?? [];
    }

    public static IReadOnlyDictionary<(string Scenario, string Asset), (string Severity, HashSet<string> Paths)>? GroupExposures(
        Specimen observation)
    {
        var groups = new Dictionary<(string, string), (string Severity, HashSet<string> Paths)>();
        foreach (Support support in observation.ResolvedSupports)
        {
            var key = (support.Scenario, support.Asset);
            if (!groups.TryGetValue(key, out var group))
            {
                groups[key] = (support.Severity, [support.Path]);
                continue;
            }

            if (!SeverityBandsCompatible(group.Severity, support.Severity))
                return null;
            group.Paths.Add(support.Path);
        }

        return groups;
    }

    public static string ClassifyPair(Specimen accepted, Specimen observed)
    {
        if (accepted.ResolvedScope != observed.ResolvedScope)
            return "incomparable_scope";
        if (accepted.ResolvedProjection != observed.ResolvedProjection)
            return "incomparable_projection";

        IReadOnlyDictionary<(string Scenario, string Asset), (string Severity, HashSet<string> Paths)>? before =
            GroupExposures(accepted);
        IReadOnlyDictionary<(string Scenario, string Asset), (string Severity, HashSet<string> Paths)>? after =
            GroupExposures(observed);
        if (accepted.Capture == observed.Capture)
        {
            bool same = accepted.SealedPin == observed.SealedPin &&
                EffectiveAligned(accepted, observed) &&
                accepted.Complete == observed.Complete &&
                before is not null && after is not null &&
                ExposureGroupsEqual(before, after);
            same |= before is null && after is null && SupportListsEqual(accepted.ResolvedSupports, observed.ResolvedSupports);
            return same ? "duplicate" : "integrity_conflict";
        }

        if (!accepted.Complete || !observed.Complete || before is null || after is null)
            return "unknown";
        if (!LaterEffective(observed, accepted))
            return "no_forward_transition";
        return "comparison_eligible";
    }

    public static string ClassifyLedgerPair(Observation accepted, Observation observed, Scope? scope = null)
    {
        ArgumentNullException.ThrowIfNull(accepted);
        ArgumentNullException.ThrowIfNull(observed);

        if (accepted.Format != observed.Format
            || (accepted.Format == PostureLedger.FormatCurrent && (accepted.Comparison is null || observed.Comparison is null)))
            return "incomparable_projection";

        Specimen acceptedSpecimen = ToSpecimen(accepted, scope);
        Specimen observedSpecimen = ToSpecimen(observed, scope);
        return ClassifyPair(acceptedSpecimen, observedSpecimen);
    }

    internal static Specimen ToSpecimen(Observation observation, Scope? scope)
    {
        Projection projection = ToProjection(observation);
        DateTime effectiveUtc = observation.EffectiveUtc.Kind == DateTimeKind.Utc
            ? observation.EffectiveUtc
            : observation.EffectiveUtc.ToUniversalTime();
        return new(observation.CaptureId.ToString("D"), 0, observation.EvidenceSha256,
            observation.Complete, SupportsFromExposures(observation.Exposures, observation.Format), scope, projection, effectiveUtc);
    }

    internal static Projection ToProjection(Observation observation)
    {
        if (observation.Format == PostureLedger.FormatCurrent && observation.Comparison is { } comparison)
        {
            return new(comparison.ScoreModelId, comparison.ComparisonPolicyId, comparison.ExposureIdentityId,
                comparison.CriticalityMethodId, comparison.CoverageSemanticsId);
        }

        return ProjectionFromSha256(observation.ProjectionSha256);
    }

    internal static Projection ProjectionFromSha256(string projectionSha256) =>
        new(projectionSha256, projectionSha256, projectionSha256, projectionSha256, projectionSha256);

    internal static Support[] SupportsFromExposures(Exposure[] exposures, int format)
    {
        List<Support> supports = [];
        foreach (Exposure exposure in exposures)
        {
            string scenario = PostureLedger.ResolveScenarioId(format, exposure.ScenarioId);
            string asset = exposure.AssetId.ToString("D");
            string severity = exposure.SeverityBand ?? (format == PostureLedger.FormatLegacy ? DefaultSeverity : "");
            foreach (Guid path in exposure.PathIds)
                supports.Add(new(scenario, asset, severity, path.ToString("D")));
        }

        return supports.ToArray();
    }

    private static bool SeverityBandsCompatible(string left, string right)
    {
        if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right))
            return string.IsNullOrEmpty(left) && string.IsNullOrEmpty(right);

        return string.Equals(left, right, StringComparison.Ordinal);
    }

    private static bool SupportListsEqual(IReadOnlyList<Support> left, IReadOnlyList<Support> right)
    {
        if (left.Count != right.Count)
            return false;
        for (int index = 0; index < left.Count; index++)
        {
            if (left[index] != right[index])
                return false;
        }

        return true;
    }

    private static bool ExposureGroupsEqual(
        IReadOnlyDictionary<(string Scenario, string Asset), (string Severity, HashSet<string> Paths)> left,
        IReadOnlyDictionary<(string Scenario, string Asset), (string Severity, HashSet<string> Paths)> right)
    {
        if (left.Count != right.Count)
            return false;
        foreach (var (key, leftGroup) in left)
        {
            if (!right.TryGetValue(key, out var rightGroup) || leftGroup.Severity != rightGroup.Severity ||
                leftGroup.Paths.Count != rightGroup.Paths.Count ||
                !leftGroup.Paths.SetEquals(rightGroup.Paths))
                return false;
        }

        return true;
    }

    private static bool EffectiveAligned(Specimen left, Specimen right) =>
        left.EffectiveUtc is { } leftUtc && right.EffectiveUtc is { } rightUtc
            ? leftUtc == rightUtc
            : left.EffectiveDay == right.EffectiveDay;

    private static bool LaterEffective(Specimen observed, Specimen accepted) =>
        observed.EffectiveUtc is { } observedUtc && accepted.EffectiveUtc is { } acceptedUtc
            ? observedUtc > acceptedUtc
            : observed.EffectiveDay > accepted.EffectiveDay;
}