using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.Connections;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.InfraEvidence;

/// <summary>Tenant-catalog SQL checkpoint for inventory change delivery streams (FND-124).</summary>
public sealed class SqlScopedInventoryChangeDeliveryCheckpoint(ISqlConnectionFactory connectionFactory)
    : IInventoryChangeDeliveryCheckpoint
{
    public async Task<InventoryChangeDeliveryCheckpointApplyResult> ApplyAsync(
        InventoryChangeDeliveryStreamKey stream,
        IReadOnlyList<InventoryChangeDeliveryObservation> observations,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(observations);
        cancellationToken.ThrowIfCancellationRequested();

        await using SqlConnection connection =
            (SqlConnection)await connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using SqlTransaction transaction =
            (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            InventoryChangeDeliveryCheckpointApplyResult result =
                await SqlInventoryChangeDeliveryCheckpointStore.ApplyAsync(
                    connection, transaction, stream, observations, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
    }
}