namespace ArchLucid.Core.InfraEvidence;

/// <summary>In-process durable checkpoint store for tests and disposable assurance trials.</summary>
public sealed class InMemoryInventoryChangeDeliveryCheckpoint : IInventoryChangeDeliveryCheckpoint
{
    private readonly object _gate = new();
    private readonly Dictionary<InventoryChangeDeliveryStreamKey, List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow>> _streams = new();

    public IReadOnlyList<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> AppliedRows(
        InventoryChangeDeliveryStreamKey stream)
    {
        lock (_gate)
        {
            return GetRows(stream).ToArray();
        }
    }

    public Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(observations);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> applied = GetRows(stream);
            InventoryChangeDeliveryCheckpointApplyResult result =
                InventoryChangeDeliveryCheckpointApplicator.Apply(applied, observations);

            if (result.AppliedObservationIds.Count > 0)
            {
                Dictionary<string, InventoryChangeDeliveryObservation> observationsById =
                    InventoryChangeDeliveryCheckpointApplicator.IndexAppliedObservations(
                        observations, result.AppliedObservationIds);
                List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> next = new(applied);

                foreach (string id in result.AppliedObservationIds)
                {
                    InventoryChangeDeliveryObservation observation = observationsById[id];
                    next.Add(new(
                        observation.Ordinal,
                        observation.ObservationId,
                        InventoryChangeDeliveryCheckpointApplicator.CanonicalizeChange(observation.Change)));
                }

                _streams[stream] = next;
            }

            return Task.FromResult(result);
        }
    }

    private List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> GetRows(InventoryChangeDeliveryStreamKey stream)
    {
        if (!_streams.TryGetValue(stream, out List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow>? rows))
        {
            rows = [];
            _streams[stream] = rows;
        }

        return rows;
    }
}