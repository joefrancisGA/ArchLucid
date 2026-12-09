using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

using Microsoft.Extensions.Logging;

using System.Text.Json;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Builds redacted whole-resource ARM JSON rows for the extractor package (inventory FND-187).
/// </summary>
public static class HostedAzureForensicArmResourceDocumentCollector
{
    internal const int MaxInlineDocumentUtf8Bytes = 512 * 1024;

    public static Task<HostedAzureForensicArmResourceDocumentCollectResult> CollectAsync(
        GetOnlyHostedAzureArmReadClient armReadClient,
        string accessToken,
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        IReadOnlyDictionary<string, string>? listDocumentsByResourceId,
        ILogger logger,
        CancellationToken cancellationToken) =>
        CollectAsync(
            armReadClient,
            accessToken,
            resources,
            listDocumentsByResourceId,
            logger,
            maxReaderGetAttemptsOverride: null,
            maxReaderGetAttemptsPerSubscriptionOverride: null,
            cancellationToken);

    internal static async Task<HostedAzureForensicArmResourceDocumentCollectResult> CollectAsync(
        GetOnlyHostedAzureArmReadClient armReadClient,
        string accessToken,
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        IReadOnlyDictionary<string, string>? listDocumentsByResourceId,
        ILogger logger,
        int? maxReaderGetAttemptsOverride,
        int? maxReaderGetAttemptsPerSubscriptionOverride,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(armReadClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(logger);

        Dictionary<string, string> listDocuments =
            listDocumentsByResourceId is null
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(listDocumentsByResourceId, StringComparer.OrdinalIgnoreCase);

        List<AzureInventoryForensicArmResourceDocumentRow> rows = [];
        List<string> warnings = [];
        HashSet<string> seenResourceIds = new(StringComparer.OrdinalIgnoreCase);
        int readerGetAttempts = 0;
        bool readerGetBudgetExhausted = false;
        int maxReaderGetAttempts =
            maxReaderGetAttemptsOverride ?? HostedAzureForensicArmReaderGetBudgetPolicy.MaxReaderGetAttemptsPerCollection;
        int maxReaderGetAttemptsPerSubscription = maxReaderGetAttemptsPerSubscriptionOverride
            ?? HostedAzureForensicArmReaderGetBudgetPolicy.MaxReaderGetAttemptsPerSubscription;
        Dictionary<string, int> readerGetAttemptsBySubscription = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> subscriptionBudgetWarningsEmitted = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (string.IsNullOrWhiteSpace(resource.ResourceId)
                || string.IsNullOrWhiteSpace(resource.ResourceType))
            {
                continue;
            }

            string resourceId = resource.ResourceId.Trim();

            if (!seenResourceIds.Add(resourceId))
            {
                continue;
            }

            if (AzureInventoryNeverShowArmTypes.ShouldOmitResource(resource.ResourceType, resourceId))
            {
                continue;
            }

            listDocuments.TryGetValue(resourceId, out string? listDocumentJson);

            bool needsReaderGet = HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(
                listDocumentJson,
                resource.ResourceType);
            string captureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.List;
            string? apiVersion = null;
            string? documentJson = listDocumentJson;

            if (needsReaderGet)
            {
                string subscriptionBudgetKey = string.Empty;
                int subscriptionReaderGetAttempts = 0;

                if (ArmResourceIdNormalizer.TryGetSubscriptionId(resourceId, out string subscriptionId))
                {
                    subscriptionBudgetKey = subscriptionId;
                    readerGetAttemptsBySubscription.TryGetValue(subscriptionBudgetKey, out subscriptionReaderGetAttempts);
                }

                bool collectionReaderGetBudgetRemaining = readerGetAttempts < maxReaderGetAttempts;
                bool subscriptionReaderGetBudgetRemaining =
                    subscriptionBudgetKey.Length is 0
                    || subscriptionReaderGetAttempts < maxReaderGetAttemptsPerSubscription;

                if (!collectionReaderGetBudgetRemaining)
                {
                    if (!readerGetBudgetExhausted)
                    {
                        readerGetBudgetExhausted = true;

                        // Keep the warning code stable for downstream consumers (telemetry aggregation, alert rules, UI mapping).
                        warnings.Add(AzureInventoryForensicCompletenessWarningCodes.ReaderGetBudgetExhausted);

                        // Emit contextual data (cap) separately so it does not change the warning identifier.
                        logger.LogWarning(
                            "Reader GET budget exhausted. MaxReaderGetAttempts={MaxReaderGetAttempts}",
                            maxReaderGetAttempts);
                    }
                }
                else if (!subscriptionReaderGetBudgetRemaining)
                {
                    if (subscriptionBudgetWarningsEmitted.Add(subscriptionBudgetKey))
                    {
                        warnings.Add(
                            $"{AzureInventoryForensicCompletenessWarningCodes.ReaderGetSubscriptionBudgetExhaustedPrefix}{subscriptionBudgetKey}");

                        logger.LogWarning(
                            "Reader GET subscription budget exhausted. SubscriptionId={SubscriptionId} MaxReaderGetAttemptsPerSubscription={MaxReaderGetAttemptsPerSubscription}",
                            subscriptionBudgetKey,
                            maxReaderGetAttemptsPerSubscription);
                    }
                }
                else
                {
                    apiVersion = HostedAzureArmResourceReaderGetApiVersionResolver.Resolve(resource.ResourceType);
                    captureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.ReaderGet;
                    readerGetAttempts++;

                    if (subscriptionBudgetKey.Length > 0)
                    {
                        readerGetAttemptsBySubscription[subscriptionBudgetKey] = subscriptionReaderGetAttempts + 1;
                    }

                    JsonElement? readerDocument = await armReadClient.TryGetArmResourceJsonAsync(
                        accessToken,
                        resourceId,
                        apiVersion,
                        cancellationToken).ConfigureAwait(false);

                    if (readerDocument is null)
                    {
                        string warningCode =
                            $"{AzureInventoryForensicCompletenessWarningCodes.ReaderGetFailedPrefix}{resourceId}";
                        warnings.Add(warningCode);
                        rows.Add(new AzureInventoryForensicArmResourceDocumentRow
                        {
                            ResourceId = resourceId,
                            ResourceType = resource.ResourceType.Trim(),
                            CaptureSource = captureSource,
                            Status = AzureInventoryForensicArmResourceDocumentStatuses.ReaderGetFailed,
                            ApiVersion = apiVersion,
                            DocumentJson = null,
                            WarningCode = warningCode,
                        });

                        continue;
                    }

                    documentJson = readerDocument.Value.GetRawText();
                }
            }

            if (string.IsNullOrWhiteSpace(documentJson))
            {
                continue;
            }

            string redacted = AzureExtractorPackageSecretPathCatalog.RedactArmResourceDocument(documentJson);
            int utf8ByteCount = System.Text.Encoding.UTF8.GetByteCount(redacted);

            if (utf8ByteCount > MaxInlineDocumentUtf8Bytes)
            {
                string spillEntry = AzureInventoryForensicArmResourceDocumentSpillPaths.BuildEntryPath(resourceId);
                rows.Add(new AzureInventoryForensicArmResourceDocumentRow
                {
                    ResourceId = resourceId,
                    ResourceType = resource.ResourceType.Trim(),
                    CaptureSource = captureSource,
                    Status = AzureInventoryForensicArmResourceDocumentStatuses.SpilledInPackage,
                    ApiVersion = apiVersion,
                    DocumentJson = redacted,
                    PackageSpillEntry = spillEntry,
                    WarningCode = null,
                });

                continue;
            }

            rows.Add(new AzureInventoryForensicArmResourceDocumentRow
            {
                ResourceId = resourceId,
                CaptureSource = captureSource,
                ResourceType = resource.ResourceType.Trim(),
                Status = AzureInventoryForensicArmResourceDocumentStatuses.Succeeded,
                ApiVersion = apiVersion,
                DocumentJson = redacted,
                PackageSpillEntry = null,
                WarningCode = null,
            });
        }

        return new HostedAzureForensicArmResourceDocumentCollectResult
        {
            Documents = rows,
            CollectionWarnings = warnings,
        };
    }
}

public sealed class HostedAzureForensicArmResourceDocumentCollectResult
{
    public required IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow> Documents { get; init; }

    public required IReadOnlyList<string> CollectionWarnings { get; init; }
}