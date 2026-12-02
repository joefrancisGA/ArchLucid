using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Collects Event Hub and Service Bus child resources for hosted Tier 2 packages (AX-DE-13).
/// </summary>
public static class HostedAzureInventoryMessagingAssociationCollector
{
    private const string EventHubApiVersion = "2021-11-01";

    private const string ServiceBusApiVersion = "2021-11-01";

    public static async Task<HostedAzureInventoryMessagingAssociationCollectResult> CollectAsync(
        GetOnlyHostedAzureArmReadClient armReadClient,
        string accessToken,
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(armReadClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(logger);

        List<AzureInventoryMessagingAssociationRow> rows = [];
        List<string> collectionWarnings = [];
        HashSet<string> seenKeys = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (string.IsNullOrWhiteSpace(resource.ResourceId))
            {
                continue;
            }

            if (resource.ResourceType.Equals("Microsoft.EventHub/namespaces", StringComparison.OrdinalIgnoreCase))
            {
                await CollectEventHubChildrenAsync(
                    armReadClient,
                    accessToken,
                    resource.ResourceId.Trim(),
                    rows,
                    seenKeys,
                    collectionWarnings,
                    logger,
                    cancellationToken).ConfigureAwait(false);

                continue;
            }

            if (resource.ResourceType.Equals("Microsoft.ServiceBus/namespaces", StringComparison.OrdinalIgnoreCase))
            {
                await CollectServiceBusChildrenAsync(
                    armReadClient,
                    accessToken,
                    resource.ResourceId.Trim(),
                    rows,
                    seenKeys,
                    collectionWarnings,
                    logger,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        return new HostedAzureInventoryMessagingAssociationCollectResult
        {
            Associations = rows,
            CollectionWarnings = collectionWarnings,
        };
    }

    private static async Task CollectEventHubChildrenAsync(
        GetOnlyHostedAzureArmReadClient armReadClient,
        string accessToken,
        string namespaceResourceId,
        List<AzureInventoryMessagingAssociationRow> rows,
        HashSet<string> seenKeys,
        List<string> collectionWarnings,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        try
        {
            HostedAzureArmChildCollectionReadResult listResult = await armReadClient.ListChildJsonElementsAsync(
                accessToken,
                namespaceResourceId,
                "eventhubs",
                EventHubApiVersion,
                "Event Hub",
                cancellationToken).ConfigureAwait(false);

            HostedAzureInventoryChildListPartialEnumeration.NotePartialCollection(
                logger,
                listResult,
                namespaceResourceId,
                "Event Hub",
                collectionWarnings,
                AzureInventoryPaasChildCompletenessWarningCodes.PartialChildEnumeration);

            foreach (JsonElement eventHub in listResult.Values)
            {
                if (!AzureInventoryMessagingAssociationExtractor.TryExtractEventHub(
                        namespaceResourceId,
                        eventHub,
                        out AzureInventoryMessagingAssociationRow? row)
                    || row is null)
                {
                    continue;
                }

                AddRow(row, rows, seenKeys);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug(
                    ex,
                    "Hosted Azure extractor skipped Event Hub children for namespace {NamespaceId}.",
                    namespaceResourceId);
            }
        }
    }

    private static async Task CollectServiceBusChildrenAsync(
        GetOnlyHostedAzureArmReadClient armReadClient,
        string accessToken,
        string namespaceResourceId,
        List<AzureInventoryMessagingAssociationRow> rows,
        HashSet<string> seenKeys,
        List<string> collectionWarnings,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        await CollectChildListAsync("queues", AzureInventoryMessagingAssociationTypes.ServiceBusQueue, "Service Bus queue")
            .ConfigureAwait(false);
        await CollectChildListAsync("topics", AzureInventoryMessagingAssociationTypes.ServiceBusTopic, "Service Bus topic")
            .ConfigureAwait(false);

        async Task CollectChildListAsync(string childCollection, string childType, string label)
        {
            try
            {
                HostedAzureArmChildCollectionReadResult result = await armReadClient.ListChildJsonElementsAsync(
                    accessToken,
                    namespaceResourceId,
                    childCollection,
                    ServiceBusApiVersion,
                    label,
                    cancellationToken).ConfigureAwait(false);

                if (result.StatusCode is < 200 or >= 300)
                {
                    collectionWarnings.Add(AzureInventoryPaasChildCompletenessWarningCodes.PartialChildEnumeration);
                    return;
                }

                HostedAzureInventoryChildListPartialEnumeration.NotePartialCollection(
                    logger,
                    result,
                    namespaceResourceId,
                    label,
                    collectionWarnings,
                    AzureInventoryPaasChildCompletenessWarningCodes.PartialChildEnumeration);

                foreach (JsonElement child in result.Values)
                {
                    if (AzureInventoryMessagingAssociationExtractor.TryExtractServiceBusChild(
                            namespaceResourceId,
                            child,
                            childType,
                            out AzureInventoryMessagingAssociationRow? row)
                        && row is not null)
                    {
                        AddRow(row, rows, seenKeys);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                collectionWarnings.Add(AzureInventoryPaasChildCompletenessWarningCodes.PartialChildEnumeration);

                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug(
                        ex,
                        "Hosted Azure extractor skipped {CollectionLabel} children for namespace {NamespaceId}.",
                        label,
                        namespaceResourceId);
                }
            }
        }
    }

    private static void AddRow(
        AzureInventoryMessagingAssociationRow row,
        List<AzureInventoryMessagingAssociationRow> rows,
        HashSet<string> seenKeys)
    {
        string key = $"{row.ParentResourceId}|{row.ChildResourceId}|{row.ChildType}";

        if (seenKeys.Add(key))
        {
            rows.Add(row);
        }
    }
}
