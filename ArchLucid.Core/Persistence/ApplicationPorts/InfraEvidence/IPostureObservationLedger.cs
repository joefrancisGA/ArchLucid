using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence;

/// <summary>Versioned, SecureNow intended-exposure observations. Counts are not risk scores.</summary>
public static class PostureLedger
{
    public const int MaxObservations = 512;
    public const int MaxSupports = 16_384;
    public const int Format = 1;

    public sealed record Exposure(Guid AssetId, Guid[] PathIds);

    public sealed record Observation(Guid CaptureId, Guid SubscriptionId, DateTime EffectiveUtc,
        string ProjectionSha256, string EvidenceSha256, bool Complete, Exposure[] Exposures);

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

        var groups = new Dictionary<Guid, HashSet<Guid>>();
        var owned = new Dictionary<Guid, Guid>();
        int total = 0;
        foreach (Exposure exposure in observation.Exposures)
        {
            if (exposure.AssetId == Guid.Empty || exposure.PathIds.Length == 0 ||
                exposure.PathIds.Length > MaxSupports - total)
                throw new ArgumentException("An exposure must have scoped asset and bounded path support.");

            total += exposure.PathIds.Length;
            if (!groups.TryGetValue(exposure.AssetId, out HashSet<Guid>? paths))
                groups.Add(exposure.AssetId, paths = []);

            foreach (Guid path in exposure.PathIds)
            {
                if (path == Guid.Empty || (owned.TryGetValue(path, out Guid asset) && asset != exposure.AssetId))
                    throw new ArgumentException("A path must bind one exact exposure asset.");
                owned[path] = exposure.AssetId;
                paths.Add(path);
            }
        }

        return observation with
        {
            Exposures = groups.OrderBy(group => group.Key)
                .Select(group => new Exposure(group.Key, group.Value.Order().ToArray())).ToArray(),
        };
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
