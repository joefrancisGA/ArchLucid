using System.Collections.Frozen;
using System.Text.Json;

using ArchLucid.Core.Integration;

namespace ArchLucid.Core.Notifications.Teams;

/// <summary>
///     Canonical catalog of integration event types eligible to fan out to Microsoft Teams via the
///     per-tenant `dbo.TenantTeamsIncomingWebhookConnections.EnabledTriggersJson` opt-in column.
/// </summary>
/// <remarks>
///     Single source of truth for the v1 trigger set defined in PENDING_QUESTIONS.md item 32 + 23 sub-bullet
///     (Resolved 2026-04-21). The Logic Apps workflow filters events server-side against this list before
///     fan-out so a disabled trigger cannot reach Teams even if upstream routing misbehaves. The HTTP API
///     validates incoming opt-in lists are a subset of <see cref="All" /> via <see cref="IsKnown" />.
/// </remarks>
public static class TeamsNotificationTriggerCatalog
{
    /// <summary>v1 default trigger set (all-on for fresh tenants and existing rows).</summary>
    public static readonly IReadOnlyList<string> All =
    [
        IntegrationEventTypes.AuthorityRunCompletedV1,
        IntegrationEventTypes.AuthorityRunFailedV1,
        IntegrationEventTypes.AuthorityRunQualityGateRejectedV1,
        IntegrationEventTypes.FindingsHighSeverityCapturedV1,
        IntegrationEventTypes.ManifestFinalizedV1,
        IntegrationEventTypes.GovernanceApprovalSubmittedV1,
        IntegrationEventTypes.GovernanceApprovalApprovedV1,
        IntegrationEventTypes.GovernanceApprovalRejectedV1,
        IntegrationEventTypes.GovernancePromotionActivatedV1,
        IntegrationEventTypes.GovernancePolicyPackPublishedV1,
        IntegrationEventTypes.AlertFiredV1,
        IntegrationEventTypes.AlertAcknowledgedV1,
        IntegrationEventTypes.AlertResolvedV1,
        IntegrationEventTypes.ComplianceDriftEscalatedV1,
        IntegrationEventTypes.AdvisoryScanCompletedV1,
        IntegrationEventTypes.SeatReservationReleasedV1
    ];

    /// <summary>O(1) membership test backing <see cref="IsKnown" />.</summary>
    private static readonly FrozenSet<string> AllSet =
        All.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Default JSON payload for the SQL column when a tenant has not explicitly chosen \u2014 mirrors the migration
    ///     default in 107.
    /// </summary>
    public static readonly string DefaultEnabledTriggersJson =
        JsonSerializer.Serialize(All);

    /// <summary>True when <paramref name="eventType" /> is one of the v1 catalog triggers.</summary>
    public static bool IsKnown(string eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
            return false;

        string canonical = IntegrationEventTypes.MapToCanonical(eventType);

        return AllSet.Contains(canonical);
    }

    /// <summary>
    ///     Deserialize <paramref name="json" /> into a deduplicated list of catalog triggers, dropping unknown / blank
    ///     entries.
    /// </summary>
    /// <remarks>
    ///     A stored empty array is an explicit opt-out. Blank, missing, malformed, or all-unknown legacy values
    ///     retain the v1 default <see cref="All" />.
    /// </remarks>
    public static IReadOnlyList<string> ParseOrDefault(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return All;

        try
        {
            string[]? parsed = JsonSerializer.Deserialize<string[]>(json);

            if (parsed is null)
                return All;

            if (parsed.Length == 0)
                return [];

            HashSet<string> filtered = parsed
                .Select(IntegrationEventTypes.MapToCanonical)
                .Where(AllSet.Contains)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (filtered.Count == 0)
                return All;

            return All.Where(filtered.Contains).ToArray();
        }
        catch (JsonException)
        {
            return All;
        }
    }

    /// <summary>
    ///     Serialize <paramref name="enabledTriggers" /> after filtering to known catalog entries; deterministic ordering
    ///     matches <see cref="All" />. An explicitly empty selection is serialized as an empty array.
    /// </summary>
    public static string Serialize(IEnumerable<string>? enabledTriggers)
    {
        if (enabledTriggers is null)
            return DefaultEnabledTriggersJson;

        string[] candidates = enabledTriggers.Select(IntegrationEventTypes.MapToCanonical).ToArray();

        if (candidates.Length == 0)
            return "[]";

        FrozenSet<string> requested = candidates
            .Where(AllSet.Contains)
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

        if (requested.Count == 0)
            return DefaultEnabledTriggersJson;

        string[] ordered = All.Where(requested.Contains).ToArray();
        return JsonSerializer.Serialize(ordered);
    }

    /// <summary>Returns the unknown trigger names in <paramref name="enabledTriggers" /> for HTTP 400 reporting.</summary>
    public static IReadOnlyList<string> Unknown(IEnumerable<string>? enabledTriggers)
    {
        if (enabledTriggers is null)
            return [];

        return enabledTriggers
            .Where(t => !string.IsNullOrWhiteSpace(t) && !IsKnown(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
