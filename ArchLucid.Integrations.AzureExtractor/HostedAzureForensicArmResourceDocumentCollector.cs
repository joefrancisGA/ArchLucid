using ArchLucid.Core.AzureExtractor;

using Microsoft.Extensions.Logging;

using System.Text.Json;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Builds redacted whole-resource ARM JSON rows for the extractor package (inventory FND-187).
/// </summary>
public static class HostedAzureForensicArmResourceDocumentCollector
{
    internal const int MaxInlineDocumentUtf8Bytes = 512 * 1024;

    public static async Task<HostedAzureForensicArmResourceDocumentCollectResult> CollectAsync(
        GetOnlyHostedAzureArmReadClient armReadClient,
        string accessToken,
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        IReadOnlyDictionary<string, string>? listDocumentsByResourceId,
        ILogger logger,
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

            bool needsReaderGet = HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(listDocumentJson);
            string captureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.List;
            string? apiVersion = null;
            string? documentJson = listDocumentJson;

            if (needsReaderGet)
            {
                apiVersion = HostedAzureArmResourceReaderGetApiVersionResolver.Resolve(resource.ResourceType);
                captureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.ReaderGet;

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

            if (string.IsNullOrWhiteSpace(documentJson))
            {
                continue;
            }

            string redacted = AzureExtractorPackageSecretPathCatalog.RedactArmResourceDocument(documentJson);
            int utf8ByteCount = System.Text.Encoding.UTF8.GetByteCount(redacted);

            if (utf8ByteCount > MaxInlineDocumentUtf8Bytes)
            {
                string warningCode =
                    $"{AzureInventoryForensicCompletenessWarningCodes.OmittedSizeCapPrefix}{resourceId}";
                warnings.Add(warningCode);
                rows.Add(new AzureInventoryForensicArmResourceDocumentRow
                {
                    ResourceId = resourceId,
                    ResourceType = resource.ResourceType.Trim(),
                    CaptureSource = captureSource,
                    Status = AzureInventoryForensicArmResourceDocumentStatuses.OmittedPackageSizeCap,
                    ApiVersion = apiVersion,
                    DocumentJson = null,
                    WarningCode = warningCode,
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