using ArchLucid.Core.InfraEvidence;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.InfraEvidence;

internal static class SqlInventoryChangeDeliveryCheckpointStore
{
    public static async Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(observations);

        List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> durable =
            await LoadRelevantAppliedRowsAsync(connection, transaction, stream, observations, cancellationToken)
                .ConfigureAwait(false);
        InventoryChangeDeliveryCheckpointApplyResult result =
            InventoryChangeDeliveryCheckpointApplicator.Apply(durable, observations);

        if (result.AppliedObservationIds.Count == 0)
            return result;

        Dictionary<string, InventoryChangeDeliveryObservation> observationsById =
            InventoryChangeDeliveryCheckpointApplicator.IndexAppliedObservations(
                observations, result.AppliedObservationIds);

        const string insertSql = """
            INSERT dbo.InventoryChangeDeliveryCheckpointApplied
                (TenantId, WorkspaceId, ProjectId, SubscriptionId, Ordinal, ObservationId, Payload)
            VALUES
                (@TenantId, @WorkspaceId, @ProjectId, @SubscriptionId, @Ordinal, @ObservationId, @Payload);
            """;

        foreach (string id in result.AppliedObservationIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            InventoryChangeDeliveryObservation observation = observationsById[id];

            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertSql,
                    new
                    {
                        stream.TenantId,
                        stream.WorkspaceId,
                        stream.ProjectId,
                        stream.SubscriptionId,
                        observation.Ordinal,
                        observation.ObservationId,
                        Payload = InventoryChangeDeliveryCheckpointApplicator.CanonicalizeChange(observation.Change),
                    },
                    transaction,
                    cancellationToken: cancellationToken)).ConfigureAwait(false);
        }

        return result;
    }

    public static async Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyWriteAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryCheckpointWrite> writes,
        CancellationToken cancellationToken)
    {
        if (writes.Count == 0)
            return new InventoryChangeDeliveryCheckpointApplyResult(0, 0, Array.Empty<string>());

        int maxOrdinal = await ReadMaxOrdinalAsync(connection, transaction, stream, cancellationToken).ConfigureAwait(false);
        List<InventoryChangeDeliveryObservation> observations = new(writes.Count);

        for (int index = 0; index < writes.Count; index++)
        {
            InventoryChangeDeliveryCheckpointWrite write = writes[index];
            observations.Add(new(maxOrdinal + index + 1, write.ObservationId, write.Change));
        }

        return await ApplyAsync(connection, transaction, stream, observations, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<int> ReadMaxOrdinalAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        InventoryChangeDeliveryStreamKey stream,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT COALESCE(MAX(Ordinal), 0)
            FROM dbo.InventoryChangeDeliveryCheckpointApplied WITH (UPDLOCK, HOLDLOCK)
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
              AND SubscriptionId = @SubscriptionId;
            """;

        return await connection.QuerySingleAsync<int>(
            new CommandDefinition(
                sql,
                stream,
                transaction,
                cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow>> LoadRelevantAppliedRowsAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken)
    {
        int maxOrdinal = await ReadMaxOrdinalAsync(connection, transaction, stream, cancellationToken).ConfigureAwait(false);
        Dictionary<(int Ordinal, string ObservationId), InventoryChangeDeliveryCheckpointApplicator.AppliedRow> rows = new();

        if (observations.Count > 0)
        {
            foreach (InventoryChangeDeliveryCheckpointApplicator.AppliedRow row in await QueryMatchingRowsAsync(
                         connection, transaction, stream, observations, cancellationToken).ConfigureAwait(false))
            {
                rows[(row.Ordinal, row.ObservationId)] = row;
            }
        }

        if (maxOrdinal > 0 && !rows.Keys.Any(key => key.Ordinal == maxOrdinal))
        {
            InventoryChangeDeliveryCheckpointApplicator.AppliedRow? maxRow =
                await ReadRowByOrdinalAsync(connection, transaction, stream, maxOrdinal, cancellationToken)
                    .ConfigureAwait(false);

            if (maxRow is not null)
                rows[(maxRow.Ordinal, maxRow.ObservationId)] = maxRow;
        }

        return rows.Values.OrderBy(static row => row.Ordinal).ToList();
    }

    private static async Task<List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow>> QueryMatchingRowsAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken)
    {
        DynamicParameters parameters = new(stream);
        List<string> ordinalParams = new(observations.Count);
        List<string> idParams = new(observations.Count);

        for (int index = 0; index < observations.Count; index++)
        {
            string ordinalName = "@o" + index;
            string idName = "@i" + index;
            ordinalParams.Add(ordinalName);
            idParams.Add(idName);
            parameters.Add(ordinalName, observations[index].Ordinal);
            parameters.Add(idName, observations[index].ObservationId);
        }

        string sql = """
            SELECT Ordinal, ObservationId, Payload
            FROM dbo.InventoryChangeDeliveryCheckpointApplied
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
              AND SubscriptionId = @SubscriptionId
              AND (Ordinal IN ({0}) OR ObservationId IN ({1}));
            """;

        sql = string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            sql,
            string.Join(",", ordinalParams),
            string.Join(",", idParams));

        return await ReadAppliedRowsAsync(
            connection,
            new CommandDefinition(sql, parameters, transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<InventoryChangeDeliveryCheckpointApplicator.AppliedRow?> ReadRowByOrdinalAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        InventoryChangeDeliveryStreamKey stream,
        int ordinal,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT Ordinal, ObservationId, Payload
            FROM dbo.InventoryChangeDeliveryCheckpointApplied
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
              AND SubscriptionId = @SubscriptionId AND Ordinal = @Ordinal;
            """;

        List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> rows = await ReadAppliedRowsAsync(
            connection,
            new CommandDefinition(
                sql,
                new
                {
                    stream.TenantId,
                    stream.WorkspaceId,
                    stream.ProjectId,
                    stream.SubscriptionId,
                    Ordinal = ordinal,
                },
                transaction,
                cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.Count == 0 ? null : rows[0];
    }

    private static async Task<List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow>> ReadAppliedRowsAsync(
        SqlConnection connection,
        CommandDefinition command)
    {
        IEnumerable<(int Ordinal, string ObservationId, string Payload)> rows =
            await connection.QueryAsync<(int Ordinal, string ObservationId, string Payload)>(command).ConfigureAwait(false);

        return rows.Select(static row => new InventoryChangeDeliveryCheckpointApplicator.AppliedRow(
            row.Ordinal, row.ObservationId, row.Payload)).ToList();
    }
}