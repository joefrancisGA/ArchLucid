namespace ArchLucid.Core.InfraEvidence;

/// <summary>In-process durable checkpoint store for tests and disposable assurance trials.</summary>
public sealed class InMemoryInventoryChangeDeliveryCheckpoint : IInventoryChangeDeliveryCheckpoint
{
    private readonly object _gate = new();
    private List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> _applied = [];

    public IReadOnlyList<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> AppliedRows
    {
        get
        {
            lock (_gate)
            {
                return _applied.ToArray();
            }
        }
    }

    public Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(observations);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            InventoryChangeDeliveryCheckpointApplyResult result =
                InventoryChangeDeliveryCheckpointApplicator.Apply(_applied, observations);
            if (result.AppliedObservationIds.Count > 0)
            {
                Dictionary<string, InventoryChangeDeliveryObservation> observationsById =
                    InventoryChangeDeliveryCheckpointApplicator.IndexAppliedObservations(
                        observations, result.AppliedObservationIds);
                List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> next = new(_applied);
                foreach (string id in result.AppliedObservationIds)
                {
                    InventoryChangeDeliveryObservation observation = observationsById[id];
                    next.Add(new(
                        observation.Ordinal,
                        observation.ObservationId,
                        InventoryChangeDeliveryCheckpointApplicator.CanonicalizeChange(observation.Change)));
                }

                _applied = next;
            }

            return Task.FromResult(result);
        }
    }
}