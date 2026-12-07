using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArchLucid.Application.OperationalDependencies;

public enum OperationalRiskBand { Low, Moderate, High, Critical }

public sealed record OperationalPolicyWindow(DateTimeOffset FromUtc, DateTimeOffset ToUtc);

/// <summary>Tenant settings for this project or one exact modeled service. Null fields inherit.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record OperationalSafetyPolicy(
    bool? CriticalService = null,
    int? MaximumCriticalOutages = null,
    int? MinimumAvailabilityBasisPoints = null,
    int? MaximumDowntimeSeconds = null,
    IReadOnlyList<OperationalPolicyWindow>? MaintenanceWindows = null,
    IReadOnlyList<OperationalPolicyWindow>? ChangeFreezes = null,
    OperationalRiskBand? MaximumOperationalRisk = null,
    int? MinimumAvailableOperators = null,
    bool? RequireRollbackEvidence = null,
    bool? PreferStaffedWindow = null,
    bool? PreferReversibleChange = null);

public sealed record VersionedOperationalSafetyPolicy(Guid Revision, OperationalSafetyPolicy Policy);

/// <summary>Immutable effective policy and the two revisions from which it was resolved.</summary>
public sealed record PinnedOperationalSafetyPolicy(
    int SchemaVersion,
    OperationalDependencyScope Scope,
    string ServiceId,
    Guid? ProjectRevision,
    Guid? ServiceRevision,
    OperationalSafetyPolicy Effective,
    IReadOnlyList<string> Sources,
    string? UnavailableReason,
    string Pin);

public static class OperationalSafetyPolicyRules
{
    public const int SchemaVersion = 1;
    public const int MaxWindowsPerLayer = 4;
    private const int MaxWindowSeconds = 366 * 24 * 60 * 60;
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<string> Validate(OperationalSafetyPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        List<string> errors = [];
        if (policy.MaximumCriticalOutages is < 0 or > 4096)
            errors.Add("critical-outage-count-out-of-range");
        if (policy.MinimumAvailabilityBasisPoints is < 0 or > 10_000)
            errors.Add("availability-basis-points-out-of-range");
        if (policy.MaximumDowntimeSeconds is < 0 or > MaxWindowSeconds)
            errors.Add("downtime-seconds-out-of-range");
        if (policy.MinimumAvailableOperators is < 0 or > 4096)
            errors.Add("staffing-count-out-of-range");
        if (policy.MaximumOperationalRisk is { } risk && !Enum.IsDefined(risk))
            errors.Add("invalid-operational-risk-band");

        CheckWindows(policy.MaintenanceWindows, "maintenance", errors);
        CheckWindows(policy.ChangeFreezes, "freeze", errors);
        return errors.AsReadOnly();
    }

    public static bool IsValidServiceId(string serviceId) =>
        serviceId is { Length: > 0 and <= 2048 } && serviceId == serviceId.Trim() && !serviceId.Any(char.IsControl);

    public static PinnedOperationalSafetyPolicy Resolve(
        OperationalDependencyScope scope, string serviceId, VersionedOperationalSafetyPolicy? project,
        VersionedOperationalSafetyPolicy? service, string? unavailableReason = null)
    {
        if (!scope.IsComplete || !IsValidServiceId(serviceId))
            throw new ArgumentException("A complete project scope and exact service ID are required.");

        if (!IsValidLayer(project) || !IsValidLayer(service))
            unavailableReason ??= "stored-policy-cannot-be-validated";

        OperationalSafetyPolicy broad = project?.Policy ?? new();
        OperationalSafetyPolicy exact = service?.Policy ?? new();
        OperationalSafetyPolicy effective = unavailableReason is null
            ? new(
                CriticalService: RequiredTrueOrInherited(broad.CriticalService, exact.CriticalService),
                MaximumCriticalOutages: StrictMin(broad.MaximumCriticalOutages, exact.MaximumCriticalOutages),
                MinimumAvailabilityBasisPoints: StrictMax(broad.MinimumAvailabilityBasisPoints, exact.MinimumAvailabilityBasisPoints),
                MaximumDowntimeSeconds: StrictMin(broad.MaximumDowntimeSeconds, exact.MaximumDowntimeSeconds),
                MaintenanceWindows: Intersect(broad.MaintenanceWindows, exact.MaintenanceWindows),
                ChangeFreezes: Union(broad.ChangeFreezes, exact.ChangeFreezes),
                MaximumOperationalRisk: MoreRestrictiveRisk(broad.MaximumOperationalRisk, exact.MaximumOperationalRisk),
                MinimumAvailableOperators: StrictMax(broad.MinimumAvailableOperators, exact.MinimumAvailableOperators),
                RequireRollbackEvidence: RequiredTrueOrInherited(broad.RequireRollbackEvidence, exact.RequireRollbackEvidence),
                PreferStaffedWindow: exact.PreferStaffedWindow ?? broad.PreferStaffedWindow,
                PreferReversibleChange: exact.PreferReversibleChange ?? broad.PreferReversibleChange)
            : new();

        List<string> sources = ["product-defaults-v1: unset limits are unknown; separate execution authorization is mandatory"];
        if (project is not null)
            sources.Add($"project:{project.Revision:N}");
        if (service is not null)
            sources.Add($"service:{service.Revision:N}");
        if (project is not null && service is not null)
            sources.Add("hard constraints use the stricter value; maintenance intersects; freezes combine; service preferences take precedence");

        var payload = new PinnedOperationalSafetyPolicy(SchemaVersion, scope, serviceId, project?.Revision,
            service?.Revision, effective, sources.AsReadOnly(), unavailableReason, "");
        return payload with { Pin = ComputePin(payload) };
    }

    public static bool Matches(PinnedOperationalSafetyPolicy pin, OperationalContinuityContext context) =>
        Matches(pin, context.Scope, context.ServiceId);

    internal static bool Matches(PinnedOperationalSafetyPolicy pin, OperationalDependencyScope scope, string serviceId) =>
        pin.SchemaVersion == SchemaVersion && pin.Scope == scope
        && string.Equals(pin.ServiceId, serviceId, StringComparison.Ordinal)
        && string.Equals(pin.Pin, ComputePin(pin), StringComparison.Ordinal);

    private static string ComputePin(PinnedOperationalSafetyPolicy payload) => "sha256:" + Convert.ToHexStringLower(
        SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(payload with { Pin = "" }, Wire)));

    private static bool IsValidLayer(VersionedOperationalSafetyPolicy? layer) =>
        layer is null || layer.Revision != Guid.Empty && layer.Policy is not null && Validate(layer.Policy).Count == 0;

    private static int? StrictMin(int? a, int? b) => a.HasValue && b.HasValue ? Math.Min(a.Value, b.Value) : a ?? b;
    private static int? StrictMax(int? a, int? b) => a.HasValue && b.HasValue ? Math.Max(a.Value, b.Value) : a ?? b;

    private static OperationalRiskBand? MoreRestrictiveRisk(OperationalRiskBand? a, OperationalRiskBand? b) =>
        StrictMin((int?)a, (int?)b) is int band ? (OperationalRiskBand)band : null;

    private static bool? RequiredTrueOrInherited(bool? a, bool? b) => a == true || b == true ? true : b ?? a;

    private static void CheckWindows(IReadOnlyList<OperationalPolicyWindow>? windows, string label, List<string> errors)
    {
        if (windows is null)
            return;

        if (windows.Count is < 1 or > MaxWindowsPerLayer)
        {
            errors.Add($"{label}-window-count-out-of-range");
            return;
        }

        if (windows.Any(window => !IsValidWindow(window)))
        {
            errors.Add($"invalid-{label}-window-utc-interval");
            return;
        }

        var ordered = windows.OrderBy(window => window.FromUtc).ToArray();
        if (ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.ToUtc > pair.Second.FromUtc))
            errors.Add($"overlapping-{label}-windows");
    }

    internal static bool IsValidWindow(OperationalPolicyWindow? window) =>
        window is not null && window.FromUtc.Offset == TimeSpan.Zero && window.ToUtc.Offset == TimeSpan.Zero
        && window.FromUtc.Ticks % TimeSpan.TicksPerSecond == 0 && window.ToUtc.Ticks % TimeSpan.TicksPerSecond == 0
        && window.FromUtc < window.ToUtc && window.ToUtc - window.FromUtc <= TimeSpan.FromSeconds(MaxWindowSeconds);

    internal static bool IsValidPlanningFacts(OperationalSafetyPlanningFacts? facts)
    {
        if (facts is null)
            return true;

        if (facts.ProposedWindow is { } window && !IsValidWindow(window))
            return false;
        if (facts.EstimatedDowntimeSeconds is < 0)
            return false;
        if (facts.ModeledAvailabilityBasisPoints is < 0 or > 10_000)
            return false;
        if (facts.AvailableOperators is < 0)
            return false;
        if (facts.KnownOperationalRisk is OperationalRiskBand risk
            && !Enum.IsDefined(typeof(OperationalRiskBand), risk))
            return false;

        return true;
    }

    private static IReadOnlyList<OperationalPolicyWindow>? Intersect(
        IReadOnlyList<OperationalPolicyWindow>? a, IReadOnlyList<OperationalPolicyWindow>? b)
    {
        if (a is null || b is null)
            return Union(a, b);

        return Union(a.SelectMany(left => b.Select(right => new OperationalPolicyWindow(
            left.FromUtc > right.FromUtc ? left.FromUtc : right.FromUtc,
            left.ToUtc < right.ToUtc ? left.ToUtc : right.ToUtc))).Where(window => window.FromUtc < window.ToUtc).ToArray(), []);
    }

    private static IReadOnlyList<OperationalPolicyWindow>? Union(
        IReadOnlyList<OperationalPolicyWindow>? a, IReadOnlyList<OperationalPolicyWindow>? b)
    {
        if (a is null && b is null)
            return null;

        List<OperationalPolicyWindow> result = [];
        foreach (OperationalPolicyWindow interval in (a ?? []).Concat(b ?? []).OrderBy(window => window.FromUtc))
        {
            if (result.Count > 0 && result[^1].ToUtc >= interval.FromUtc)
            {
                if (result[^1].ToUtc < interval.ToUtc)
                    result[^1] = result[^1] with { ToUtc = interval.ToUtc };
            }
            else
            {
                result.Add(interval);
            }
        }

        return result.AsReadOnly();
    }
}
