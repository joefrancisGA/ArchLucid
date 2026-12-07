using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence;

/// <summary>Versioned, SecureNow intended-exposure observations. Counts are not risk scores.</summary>
public static class PostureLedger
{
    public const int MaxObservations = 512;
    public const int MaxSupports = 16_384;
    public const int FormatLegacy = 1;
    public const int FormatCurrent = 2;
    public const string IntendedExposureScenarioId = "securenow.intended-reachability";

    public sealed record Exposure(
        Guid AssetId,
        Guid[] PathIds,
        string ScenarioId = "",
        string? SeverityBand = null,
        string? CriticalityMethodId = null,
        string? CriticalityValue = null);

    public sealed record Observation(
        Guid CaptureId,
        Guid SubscriptionId,
        DateTime EffectiveUtc,
        string ProjectionSha256,
        string EvidenceSha256,
        bool Complete,
        Exposure[] Exposures,
        int Format = FormatLegacy,
        PostureProjectionComponents? Comparison = null,
        PostureCaptureBinding? Binding = null);

    public sealed record Accepted(Guid DesignationId, DateTime AcceptedUtc, Observation Observation);

    public enum WriteResult { Recorded, Duplicate, Conflict, SourceUnavailable }

    public static bool IsSha256(string? value) => value is { Length: 64 } &&
        value.All(char.IsAsciiHexDigitUpper);

    public static Observation Freeze(Observation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (observation.CaptureId == Guid.Empty || observation.SubscriptionId == Guid.Empty ||
            observation.EffectiveUtc.Kind != DateTimeKind.Utc || !IsSha256(observation.ProjectionSha256) ||
            !IsSha256(observation.EvidenceSha256) || observation.Exposures.Length > MaxSupports)
            throw new ArgumentException("The observation must bind a scoped capture and versioned evidence.");

        DemandValid(observation);
        var groups = new Dictionary<(Guid AssetId, string ScenarioId), ExposureAggregate>();
        var owned = new Dictionary<Guid, Guid>();
        int total = 0;
        foreach (Exposure exposure in observation.Exposures)
        {
            if (exposure.AssetId == Guid.Empty || exposure.PathIds.Length == 0 ||
                exposure.PathIds.Length > MaxSupports - total)
                throw new ArgumentException("An exposure must have scoped asset and bounded path support.");

            string scenario = ResolveScenarioId(observation.Format, exposure.ScenarioId);
            if (exposure.CriticalityMethodId is null != exposure.CriticalityValue is null
                || exposure.CriticalityMethodId is { Length: > 128 }
                || exposure.CriticalityValue is { Length: > 128 })
                throw new ArgumentException("Asset criticality must bind a versioned method and value together.");

            var key = (exposure.AssetId, scenario);
            if (!groups.TryGetValue(key, out ExposureAggregate? group))
                groups.Add(key, group = new ExposureAggregate(exposure.SeverityBand, exposure.CriticalityMethodId, exposure.CriticalityValue));

            group.Merge(exposure.SeverityBand, exposure.CriticalityMethodId, exposure.CriticalityValue);
            total += exposure.PathIds.Length;
            foreach (Guid path in exposure.PathIds)
            {
                if (path == Guid.Empty || (owned.TryGetValue(path, out Guid asset) && asset != exposure.AssetId))
                    throw new ArgumentException("A path must bind one exact exposure asset.");
                owned[path] = exposure.AssetId;
                group.Paths.Add(path);
            }
        }

        return observation with
        {
            Exposures = groups.OrderBy(group => group.Key.AssetId).ThenBy(group => group.Key.ScenarioId, StringComparer.Ordinal)
                .Select(group => new Exposure(group.Key.AssetId, group.Value.Paths.Order().ToArray(), group.Key.ScenarioId,
                    group.Value.SeverityBand, group.Value.CriticalityMethodId, group.Value.CriticalityValue)).ToArray(),
        };
    }

    internal static string ResolveScenarioId(int format, string scenarioId)
    {
        if (!string.IsNullOrWhiteSpace(scenarioId))
            return scenarioId;

        if (format == FormatCurrent)
            throw new ArgumentException("Format 2 observations must bind a scenario identity per exposure.");

        return IntendedExposureScenarioId;
    }

    private static void DemandValid(Observation observation)
    {
        if (observation.Format == FormatCurrent)
        {
            if (observation.Comparison is null || observation.Binding is null)
                throw new ArgumentException("Format 2 observations must bind comparison axes and capture pins.");

            observation.Comparison.DemandValid();
            observation.Binding.DemandValid();

            string digest = PostureObservationProjection.Digest(observation.Comparison, observation.Binding, observation.Format);
            if (!string.Equals(digest, observation.ProjectionSha256, StringComparison.Ordinal))
                throw new ArgumentException("The projection digest must match the bound comparison and capture pins.");
        }
        else if (observation.Format != FormatLegacy)
            throw new ArgumentException("The posture observation format is not supported.");
    }

    private sealed class ExposureAggregate(string? severityBand, string? criticalityMethodId, string? criticalityValue)
    {
        internal string? SeverityBand { get; private set; } = severityBand;
        internal string? CriticalityMethodId { get; private set; } = criticalityMethodId;
        internal string? CriticalityValue { get; private set; } = criticalityValue;
        internal HashSet<Guid> Paths { get; } = [];

        internal void Merge(string? severityBand, string? criticalityMethodId, string? criticalityValue)
        {
            if (SeverityBand is null)
                SeverityBand = severityBand;
            else if (severityBand is not null && !string.Equals(SeverityBand, severityBand, StringComparison.Ordinal))
                throw new ArgumentException("Conflicting severity bands bind the same exposure group.");

            if (CriticalityMethodId is null && CriticalityValue is null)
            {
                CriticalityMethodId = criticalityMethodId;
                CriticalityValue = criticalityValue;
                return;
            }

            if (CriticalityMethodId != criticalityMethodId || CriticalityValue != criticalityValue)
                throw new ArgumentException("Conflicting criticality bindings share the same exposure group.");
        }
    }
}

public interface IPostureObservationLedger
{
    Task<PostureLedger.WriteResult> AppendAsync(ProjectScopeKey scope, PostureLedger.Observation observation,
        CancellationToken ct);

    Task<PostureLedger.WriteResult> AcceptAsync(ProjectScopeKey scope, Guid designationId, Guid captureId,
        Guid subscriptionId, string projectionSha256, CancellationToken ct);

    Task<PostureLedger.Accepted?> ReadAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId,
        Guid designationId, CancellationToken ct);

    /// <summary>Returns latest first across projection versions. A full page is not a completeness proof.</summary>
    Task<IReadOnlyList<PostureLedger.Observation>> ListAsync(ProjectScopeKey scope, Guid subscriptionId,
        DateTime fromUtc, DateTime throughUtc, int limit, CancellationToken ct);
}
