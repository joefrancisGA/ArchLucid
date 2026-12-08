using System.Globalization;

using Microsoft.Azure.Cosmos;

namespace ArchLucid.Persistence.Cosmos;

public sealed partial class CosmosAgentExecutionTraceRepository
{
    private const int MaxHardDeleteBatch = 10_000;

    /// <inheritdoc />
    public async Task<int> HardDeleteTracesArchivedBeforeAsync(
        DateTimeOffset archivedBeforeUtc,
        int maxRows,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        int batch = Math.Clamp(maxRows, 1, MaxHardDeleteBatch);
        string cutoff = archivedBeforeUtc.UtcDateTime.ToString("o", CultureInfo.InvariantCulture);

        Container container = await _clientFactory.GetContainerAsync(ContainerId, cancellationToken);

        QueryDefinition query = CosmosAgentTraceQueryCore.ArchivedBeforePurgeQuery(cutoff, batch);

        int deleted = 0;

        using FeedIterator<AgentTracePurgeRow> iterator = container.GetItemQueryIterator<AgentTracePurgeRow>(
            query,
            requestOptions: new QueryRequestOptions { MaxItemCount = batch });

        while (iterator.HasMoreResults && deleted < batch)
        {
            FeedResponse<AgentTracePurgeRow> page = await iterator.ReadNextAsync(cancellationToken);

            foreach (AgentTracePurgeRow row in page)
            {
                if (deleted >= batch)
                    break;

                if (string.IsNullOrWhiteSpace(row.Id) || string.IsNullOrWhiteSpace(row.RunId))
                    continue;

                await container.DeleteItemAsync<AgentTraceDocument>(
                    row.Id,
                    new PartitionKey(row.RunId),
                    cancellationToken: cancellationToken);

                deleted++;
            }
        }

        return deleted;
    }

    private sealed class AgentTracePurgeRow
    {
        public string Id { get; init; } = string.Empty;

        public string RunId { get; init; } = string.Empty;

        public string? ArchivedUtc { get; init; }
    }
}