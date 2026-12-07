using System.Text.Json;

namespace ArchLucid.Core.Integration;

/// <summary>
///     Derives Service Bus user application properties for subscription SQL filters (message body is not filterable
///     in Service Bus rules).
/// </summary>
public static class IntegrationEventServiceBusApplicationProperties
{
    /// <summary>
    ///     User property name for governance promotion environment (lowercase), used with Logic App / SQL subscription
    ///     filters.
    /// </summary>
    public const string PromotionEnvironmentPropertyName = "promotion_environment";

    /// <summary>
    ///     User property for <see cref="IntegrationEventTypes.AlertFiredV1" /> / resolved correlation (normalized
    ///     lowercase for SQL filters).
    /// </summary>
    public const string SeverityPropertyName = "severity";

    /// <summary>
    ///     User property carrying <c>deduplicationKey</c> from alert payloads (snake_case for SQL / Logic App parity with
    ///     <see cref="PromotionEnvironmentPropertyName" />).
    /// </summary>
    public const string DeduplicationKeyPropertyName = "deduplication_key";

    /// <summary>
    ///     Peek-lock redelivery cursor for multi-handler Service Bus dispatch (0-based index of the next handler to run).
    /// </summary>
    public const string HandlerDispatchStartIndexPropertyName = "integration_handler_dispatch_start_index";

    /// <summary>Reads the next handler index stamped on a redelivered integration message, or 0 when absent.</summary>
    public static int TryReadHandlerDispatchStartIndex(IReadOnlyDictionary<string, object> applicationProperties)
    {
        ArgumentNullException.ThrowIfNull(applicationProperties);

        if (!applicationProperties.TryGetValue(HandlerDispatchStartIndexPropertyName, out object? raw))
            return 0;

        return raw switch
        {
            int i when i >= 0 => i,
            long l when l >= 0 && l <= int.MaxValue => (int)l,
            string s when int.TryParse(s, out int parsed) && parsed >= 0 => parsed,
            _ => 0,
        };
    }

    /// <summary>Resolves optional application properties from the UTF-8 JSON payload for outbox drain or direct publish.</summary>
    public static IReadOnlyDictionary<string, object>? TryResolveForPublish(string eventType,
        ReadOnlyMemory<byte> payloadUtf8)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);

        if (payloadUtf8.IsEmpty)
            return null;

        if (IntegrationEventTypes.AreEquivalent(eventType, IntegrationEventTypes.GovernancePromotionActivatedV1))
            return TryResolveGovernancePromotionActivated(payloadUtf8);

        if (IntegrationEventTypes.AreEquivalent(eventType, IntegrationEventTypes.AlertFiredV1))
            return TryResolveAlertFired(payloadUtf8);

        if (IntegrationEventTypes.AreEquivalent(eventType, IntegrationEventTypes.AlertResolvedV1)
            || IntegrationEventTypes.AreEquivalent(eventType, IntegrationEventTypes.AlertAcknowledgedV1))
            return TryResolveAlertResolved(payloadUtf8);

        return null;
    }

    private static IReadOnlyDictionary<string, object>? TryResolveGovernancePromotionActivated(
        ReadOnlyMemory<byte> payloadUtf8)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(payloadUtf8);

            if (!TryGetStringPropertyCaseInsensitive(doc.RootElement, "targetEnvironment", out string? env)
                && !TryGetStringPropertyCaseInsensitive(doc.RootElement, "environment", out env))
                return null;

            if (string.IsNullOrWhiteSpace(env))
                return null;

            Dictionary<string, object> map = new(StringComparer.Ordinal)
            {
                [PromotionEnvironmentPropertyName] = env.Trim().ToLowerInvariant()
            };

            return map;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IReadOnlyDictionary<string, object>? TryResolveAlertFired(ReadOnlyMemory<byte> payloadUtf8)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(payloadUtf8);
            Dictionary<string, object> map = new(StringComparer.Ordinal);

            if (TryGetStringPropertyCaseInsensitive(doc.RootElement, "severity", out string? sev) &&
                !string.IsNullOrWhiteSpace(sev))
            {
                map[SeverityPropertyName] = sev.Trim().ToLowerInvariant();
            }

            if (!TryGetStringPropertyCaseInsensitive(doc.RootElement, "deduplicationKey", out string? dedupe))
                return map.Count > 0 ? map : null;

            if (!string.IsNullOrWhiteSpace(dedupe))
                map[DeduplicationKeyPropertyName] = dedupe.Trim();

            return map.Count > 0 ? map : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IReadOnlyDictionary<string, object>? TryResolveAlertResolved(ReadOnlyMemory<byte> payloadUtf8)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(payloadUtf8);

            if (!TryGetStringPropertyCaseInsensitive(doc.RootElement, "deduplicationKey", out string? dedupe))
                return null;

            if (string.IsNullOrWhiteSpace(dedupe))
                return null;

            Dictionary<string, object> map = new(StringComparer.Ordinal)
            {
                [DeduplicationKeyPropertyName] = dedupe.Trim()
            };

            return map;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryGetStringPropertyCaseInsensitive(JsonElement root, string propertyName, out string? value) =>
        IntegrationEventServiceBusScalarReader.TryGetProperty(root, propertyName, out value);
}
