using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Read-only longitudinal assessment of the receipt-bound intended-exposure asset count.</summary>
public sealed class SecureNowPostureTrend(IPostureObservationLedger ledger, IScopeContextProvider scopes)
{
    public enum Status { Known, Unknown, Incomparable }

    public sealed record Result(Status State, string Reason, Guid? LatestCapture, Guid? BaselineDesignation,
        int? ExposureCount, int? BaselineDelta, int? WindowDelta, double? ChangePerDay,
        TimeSpan? ObservedAboveBaselineSpan, Guid[] NewlyExposedAssets);

    internal sealed record ScopedResult(Result Trend, ProjectScopeKey Scope, Guid SubscriptionId,
        DateTime? ObservedUtc, string? ProjectionSha256);

    public async Task<Result> ReadAsync(Guid subscriptionId, Guid designation, DateTime asOfUtc,
        TimeSpan window, TimeSpan maxGap, CancellationToken ct) =>
        (await ReadScopedAsync(subscriptionId, designation, asOfUtc, window, maxGap, ct)).Trend;

    internal async Task<ScopedResult> ReadScopedAsync(Guid subscriptionId, Guid designation, DateTime asOfUtc,
        TimeSpan window, TimeSpan maxGap, CancellationToken ct)
    {
        Validate(asOfUtc, window, maxGap);
        ProjectScopeKey scope = ProjectScopeKey.From(scopes.GetCurrentScope());
        var baseline = await ledger.ReadAcceptanceAsync(scope, subscriptionId, designation, ct);
        var observations = await ledger.ListAsync(scope, subscriptionId, asOfUtc - window - maxGap,
            asOfUtc, MaxObservations, ct);
        var deterioration = SecureNowPostureDeterioration.Evaluate(subscriptionId, baseline, observations,
            asOfUtc, window, maxGap);
        Observation? latest = deterioration.LatestCapture is { } capture
            ? observations.FirstOrDefault(item => item.CaptureId == capture)
            : null;
        return new(Map(deterioration), scope, subscriptionId, latest?.EffectiveUtc, latest?.ProjectionSha256);
    }

    internal static Result Assess(Guid subscription, Accepted? accepted, IReadOnlyList<Observation> history,
        DateTime asOfUtc, TimeSpan window, TimeSpan maxGap) =>
        Map(SecureNowPostureDeterioration.Evaluate(subscription, accepted, history, asOfUtc, window, maxGap));

    private static Result Map(SecureNowPostureDeterioration.Result assess) => new(
        MapStatus(assess.State), assess.Reason, assess.LatestCapture, assess.BaselineDesignation,
        assess.AbsoluteExposure, assess.BaselineDelta, assess.WindowDelta, assess.ChangePerDay,
        assess.ObservedAboveBaselineSpan, assess.NewlyExposedAssets);

    private static Status MapStatus(SecureNowPostureDeterioration.Status state) => state switch
    {
        SecureNowPostureDeterioration.Status.Known => Status.Known,
        SecureNowPostureDeterioration.Status.Unknown => Status.Unknown,
        SecureNowPostureDeterioration.Status.Incomparable => Status.Incomparable,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    private static void Validate(DateTime asOfUtc, TimeSpan window, TimeSpan maxGap)
    {
        if (asOfUtc.Kind != DateTimeKind.Utc || window <= TimeSpan.Zero || window > TimeSpan.FromDays(730) ||
            maxGap <= TimeSpan.Zero || maxGap > window || asOfUtc.Ticks < window.Ticks + maxGap.Ticks)
            throw new ArgumentException("Provide a UTC evaluation time and a bounded window and observation gap.");
    }
}