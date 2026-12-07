using System.Text.Json;

namespace ArchLucid.Core.InfraEvidence;

/// <summary>Shared apply semantics mirrored from scripts/assurance/replay_synthetic_observation_checkpoint.py.</summary>
public static class InventoryChangeDeliveryCheckpointApplicator
{
    public sealed record AppliedRow(int Ordinal, string ObservationId, string CanonicalPayload);

    public static string CanonicalizeChange(JsonElement change) =>
        InventoryChangeDeliveryCheckpointCanonicalJson.Canonicalize(change);

    public static InventoryChangeDeliveryCheckpointApplyResult Apply(
        IReadOnlyList<AppliedRow> durableRows,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations)
    {
        ArgumentNullException.ThrowIfNull(durableRows);
        ArgumentNullException.ThrowIfNull(observations);

        int start = durableRows.Count == 0 ? 0 : durableRows.Max(static r => r.Ordinal);
        int last = start;
        List<string> applied = new();
        Dictionary<int, AppliedRow> byOrdinal = durableRows.ToDictionary(static r => r.Ordinal);
        Dictionary<string, AppliedRow> byId =
            durableRows.ToDictionary(static r => r.ObservationId, StringComparer.Ordinal);

        foreach (InventoryChangeDeliveryObservation item in observations)
        {
            ValidateObservationShape(item);

            int order = item.Ordinal;
            string key = item.ObservationId;
            string canonical = InventoryChangeDeliveryCheckpointCanonicalJson.Canonicalize(item.Change);

            AppliedRow? existing = TryFindExisting(byOrdinal, byId, order, key);
            if (existing is not null)
            {
                if (existing.Ordinal != order || !string.Equals(existing.ObservationId, key, StringComparison.Ordinal)
                    || !string.Equals(existing.CanonicalPayload, canonical, StringComparison.Ordinal))
                {
                    throw new InventoryChangeDeliveryCheckpointRejectedException(
                        InventoryChangeDeliveryCheckpointRejectReason.IdentityConflict,
                        "replayed observation conflicts with durable identity or content");
                }

                continue;
            }

            if (order != last + 1)
            {
                throw new InventoryChangeDeliveryCheckpointRejectedException(
                    InventoryChangeDeliveryCheckpointRejectReason.SequenceGap,
                    "observation gap");
            }

            AppliedRow row = new(order, key, canonical);
            byOrdinal[order] = row;
            byId[key] = row;
            applied.Add(key);
            last = order;
        }

        return new InventoryChangeDeliveryCheckpointApplyResult(start, last, applied.ToArray());
    }

    /// <summary>
    /// Indexes only newly applied ids. Exact replays in the same batch share an id and must not throw.
    /// </summary>
    public static Dictionary<string, InventoryChangeDeliveryObservation> IndexAppliedObservations(
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        IReadOnlyList<string> appliedObservationIds)
    {
        ArgumentNullException.ThrowIfNull(observations);
        ArgumentNullException.ThrowIfNull(appliedObservationIds);

        HashSet<string> applied = new(appliedObservationIds, StringComparer.Ordinal);
        Dictionary<string, InventoryChangeDeliveryObservation> byId = new(StringComparer.Ordinal);

        foreach (InventoryChangeDeliveryObservation observation in observations)
        {
            if (!applied.Contains(observation.ObservationId))
                continue;

            byId.TryAdd(observation.ObservationId, observation);
        }

        return byId;
    }

    private static AppliedRow? TryFindExisting(
        IReadOnlyDictionary<int, AppliedRow> byOrdinal,
        IReadOnlyDictionary<string, AppliedRow> byId,
        int order,
        string key)
    {
        byOrdinal.TryGetValue(order, out AppliedRow? byOrder);
        byId.TryGetValue(key, out AppliedRow? byObservation);
        if (byOrder is null && byObservation is null)
        {
            return null;
        }

        if (byOrder is not null && byObservation is not null && !ReferenceEquals(byOrder, byObservation))
        {
            throw new InventoryChangeDeliveryCheckpointRejectedException(
                InventoryChangeDeliveryCheckpointRejectReason.IdentityConflict,
                "replayed observation conflicts with durable identity or content");
        }

        return byOrder ?? byObservation;
    }

    private static void ValidateObservationShape(InventoryChangeDeliveryObservation item)
    {
        if (item.Ordinal < 1 || string.IsNullOrWhiteSpace(item.ObservationId)
            || item.Change.ValueKind is JsonValueKind.Undefined)
        {
            throw new InventoryChangeDeliveryCheckpointRejectedException(
                InventoryChangeDeliveryCheckpointRejectReason.InvalidObservation,
                item.Change.ValueKind is JsonValueKind.Undefined
                    ? "invalid synthetic observation"
                    : "invalid synthetic ordinal or identity");
        }

        if (item.Change.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array or JsonValueKind.String
            or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null))
        {
            throw new InventoryChangeDeliveryCheckpointRejectedException(
                InventoryChangeDeliveryCheckpointRejectReason.InvalidObservation,
                "invalid synthetic observation");
        }
    }
}