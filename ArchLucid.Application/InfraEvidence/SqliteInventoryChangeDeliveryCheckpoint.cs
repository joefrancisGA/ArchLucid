using System.Text.Json;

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
        _connection = new SqliteConnection($"Data Source={databasePath}");
        _connection.Open();
        using SqliteCommand create = _connection.CreateCommand();
        create.CommandText =
            "CREATE TABLE IF NOT EXISTS applied (ordinal INTEGER PRIMARY KEY, "
            + "observation_id TEXT UNIQUE NOT NULL, payload TEXT NOT NULL)";
        create.ExecuteNonQuery();
    }

    public Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(observations);
        cancellationToken.ThrowIfCancellationRequested();

        using SqliteTransaction transaction = _connection.BeginTransaction();
        try
        {
            List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> durable = LoadAppliedRows(transaction);
            InventoryChangeDeliveryCheckpointApplyResult result =
                InventoryChangeDeliveryCheckpointApplicator.Apply(durable, observations);
            Dictionary<string, InventoryChangeDeliveryObservation> observationsById = observations
                .ToDictionary(o => o.ObservationId, StringComparer.Ordinal);
            foreach (string id in result.AppliedObservationIds)
            {
                InventoryChangeDeliveryObservation observation = observationsById[id];
                string canonical = InventoryChangeDeliveryCheckpointApplicator.CanonicalizeChange(observation.Change);
                using SqliteCommand insert = _connection.CreateCommand();
                insert.Transaction = transaction;
                insert.CommandText = "INSERT INTO applied VALUES (@ordinal, @id, @payload)";
                insert.Parameters.AddWithValue("@ordinal", observation.Ordinal);
                insert.Parameters.AddWithValue("@id", observation.ObservationId);
                insert.Parameters.AddWithValue("@payload", canonical);
                insert.ExecuteNonQuery();
            }

            transaction.Commit();
            return Task.FromResult(result);
        }
        catch
        {
            transaction.Rollback();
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

    private List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> LoadAppliedRows(SqliteTransaction transaction)
    {
        using SqliteCommand command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT ordinal, observation_id, payload FROM applied ORDER BY ordinal";
        using SqliteDataReader reader = command.ExecuteReader();
        List<InventoryChangeDeliveryCheckpointApplicator.AppliedRow> rows = new();
        while (reader.Read())
        {
            rows.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
        }

        return rows;
    }
}