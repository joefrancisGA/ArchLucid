using ArchLucid.Core.InfraEvidence;

using Microsoft.Data.Sqlite;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>SQLite-backed checkpoint matching replay_synthetic_observation_checkpoint.py transaction semantics.</summary>
public sealed class SqliteInventoryChangeDeliveryCheckpoint : IInventoryChangeDeliveryCheckpoint, IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteInventoryChangeDeliveryCheckpoint(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        // Builder treats the whole path as DataSource so ";Mode=..." cannot inject connection options.
        string connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ConnectionString;
        _connection = new SqliteConnection(connectionString);
        _connection.Open();
        using SqliteCommand create = _connection.CreateCommand();
        create.CommandText =
            "CREATE TABLE IF NOT EXISTS applied (ordinal INTEGER PRIMARY KEY, "
            + "observation_id TEXT UNIQUE NOT NULL, payload TEXT NOT NULL)";
        create.ExecuteNonQuery();
    }

    public async Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(observations);
        _ = stream;
        cancellationToken.ThrowIfCancellationRequested();

        await using SqliteTransaction transaction =
            (SqliteTransaction)await _connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> durable =
                await LoadRelevantAppliedRowsAsync(transaction, observations, cancellationToken).ConfigureAwait(false);
            InventoryChangeDeliveryCheckpointApplyResult result =
                InventoryChangeDeliveryCheckpointApplicator.Apply(durable, observations);
            Dictionary<string, InventoryChangeDeliveryObservation> observationsById =
                InventoryChangeDeliveryCheckpointApplicator.IndexAppliedObservations(
                    observations, result.AppliedObservationIds);
            using SqliteCommand insert = _connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO applied VALUES (@ordinal, @id, @payload)";
            SqliteParameter ordinal = insert.Parameters.Add("@ordinal", SqliteType.Integer);
            SqliteParameter observationId = insert.Parameters.Add("@id", SqliteType.Text);
            SqliteParameter payload = insert.Parameters.Add("@payload", SqliteType.Text);

            foreach (string id in result.AppliedObservationIds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                InventoryChangeDeliveryObservation observation = observationsById[id];
                ordinal.Value = observation.Ordinal;
                observationId.Value = observation.ObservationId;
                payload.Value = InventoryChangeDeliveryCheckpointApplicator.CanonicalizeChange(observation.Change);
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public IReadOnlyList<string> ListObservationIdsOrdered()
    {
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT observation_id FROM applied ORDER BY ordinal";
        using SqliteDataReader reader = command.ExecuteReader();
        List<string> ids = new();
        while (reader.Read())
        {
            ids.Add(reader.GetString(0));
        }

        return ids;
    }

    public void Dispose() => _connection.Dispose();

    /// <summary>
    /// Loads only the committed max ordinal row plus durable rows that collide with the batch
    /// (by ordinal or observation id), matching the Python checkpoint's per-apply query shape.
    /// </summary>
    private static async Task<List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow>> LoadRelevantAppliedRowsAsync(
        SqliteTransaction transaction,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken)
    {
        int maxOrdinal = await ReadMaxOrdinalAsync(transaction, cancellationToken).ConfigureAwait(false);
        Dictionary<(int Ordinal, string ObservationId), InventoryChangeDeliveryCheckpointApplicator.AppliedRow> rows =
            new();

        if (observations.Count > 0)
        {
            foreach (InventoryChangeDeliveryCheckpointApplicator.AppliedRow row in await QueryMatchingRowsAsync(
                         transaction, observations, cancellationToken).ConfigureAwait(false))
            {
                rows[(row.Ordinal, row.ObservationId)] = row;
            }
        }

        if (maxOrdinal > 0 && !rows.Keys.Any(key => key.Ordinal == maxOrdinal))
        {
            InventoryChangeDeliveryCheckpointApplicator.AppliedRow? maxRow =
                await ReadRowByOrdinalAsync(transaction, maxOrdinal, cancellationToken).ConfigureAwait(false);

            if (maxRow is not null)
                rows[(maxRow.Ordinal, maxRow.ObservationId)] = maxRow;
        }

        return rows.Values.OrderBy(static row => row.Ordinal).ToList();
    }

    private static async Task<int> ReadMaxOrdinalAsync(SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        using SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COALESCE(MAX(ordinal), 0) FROM applied";
        object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(scalar);
    }

    private static async Task<List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow>> QueryMatchingRowsAsync(
        SqliteTransaction transaction,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken)
    {
        List<string> ordinalParams = new(observations.Count);
        List<string> idParams = new(observations.Count);
        using SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;

        for (int index = 0; index < observations.Count; index++)
        {
            string ordinalName = "@o" + index;
            string idName = "@i" + index;
            ordinalParams.Add(ordinalName);
            idParams.Add(idName);
            command.Parameters.AddWithValue(ordinalName, observations[index].Ordinal);
            command.Parameters.AddWithValue(idName, observations[index].ObservationId);
        }

        command.CommandText =
            "SELECT ordinal, observation_id, payload FROM applied WHERE ordinal IN ("
            + string.Join(",", ordinalParams)
            + ") OR observation_id IN ("
            + string.Join(",", idParams)
            + ")";

        return await ReadAppliedRowsAsync(command, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<InventoryChangeDeliveryCheckpointApplicator.AppliedRow?> ReadRowByOrdinalAsync(
        SqliteTransaction transaction,
        int ordinal,
        CancellationToken cancellationToken)
    {
        using SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT ordinal, observation_id, payload FROM applied WHERE ordinal = @ordinal";
        command.Parameters.AddWithValue("@ordinal", ordinal);
        List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> rows =
            await ReadAppliedRowsAsync(command, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    private static async Task<List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow>> ReadAppliedRowsAsync(
        SqliteCommand command,
        CancellationToken cancellationToken)
    {
        await using SqliteDataReader reader =
            await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> rows = new();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
        }

        return rows;
    }
}
