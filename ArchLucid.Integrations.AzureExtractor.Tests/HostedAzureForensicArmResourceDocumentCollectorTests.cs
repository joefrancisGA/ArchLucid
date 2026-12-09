using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using Microsoft.Extensions.Logging.Abstractions;

using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class HostedAzureForensicArmResourceDocumentCollectorTests
{
    [Fact]
    public async Task CollectAsync_uses_reader_get_when_list_properties_are_thin()
    {
        const string armId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string thinListJson =
            """{"id":"list","type":"Microsoft.Storage/storageAccounts","properties":{"provisioningState":"Succeeded"}}""";
        const string readerJson =
            """{"id":"reader","type":"Microsoft.Storage/storageAccounts","properties":{"provisioningState":"Succeeded","supportsHttpsTrafficOnly":true}}""";

        HttpResponseMessage response = new(HttpStatusCode.OK)
        {
            Content = new StringContent(readerJson, Encoding.UTF8, "application/json"),
        };

        StubHttpMessageHandler handler = new(_ => response);
        GetOnlyHostedAzureArmReadClient client = new(new HttpClient(handler), NullLogger<GetOnlyHostedAzureArmReadClient>.Instance);

        HostedAzureForensicArmResourceDocumentCollectResult result =
            await HostedAzureForensicArmResourceDocumentCollector.CollectAsync(
                client,
                "token",
                [new HostedAzureArmResourceRecord(
                    "Microsoft.Storage/storageAccounts",
                    armId,
                    "sa1",
                    "eastus",
                    null,
                    new Dictionary<string, string>(),
                    new Dictionary<string, object?>())],
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [armId] = thinListJson },
                NullLogger.Instance,
                CancellationToken.None);

        AzureInventoryForensicArmResourceDocumentRow row = Assert.Single(result.Documents);
        Assert.Equal(AzureInventoryForensicArmResourceDocumentCaptureSources.ReaderGet, row.CaptureSource);
        Assert.Equal(AzureInventoryForensicArmResourceDocumentStatuses.Succeeded, row.Status);
        Assert.Contains("supportsHttpsTrafficOnly", row.DocumentJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CollectAsync_emits_budget_warning_when_reader_get_cap_is_reached()
    {
        const string thinListJson = """{"properties":{"provisioningState":"Succeeded"}}""";
        const string readerJson = """{"properties":{"provisioningState":"Succeeded","keyVaultUri":"https://vault"}}""";

        int getCalls = 0;
        StubHttpMessageHandler handler = new(_ =>
        {
            getCalls++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(readerJson, Encoding.UTF8, "application/json"),
            };
        });
        GetOnlyHostedAzureArmReadClient client = new(new HttpClient(handler), NullLogger<GetOnlyHostedAzureArmReadClient>.Instance);

        HostedAzureArmResourceRecord[] resources =
        [
            CreateStorageRecord("/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1"),
            CreateStorageRecord("/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa2"),
        ];

        Dictionary<string, string> listDocuments = new(StringComparer.OrdinalIgnoreCase)
        {
            [resources[0].ResourceId] = thinListJson,
            [resources[1].ResourceId] = thinListJson,
        };

        HostedAzureForensicArmResourceDocumentCollectResult result =
            await HostedAzureForensicArmResourceDocumentCollector.CollectAsync(
                client,
                "token",
                resources,
                listDocuments,
                NullLogger.Instance,
                maxReaderGetAttemptsOverride: 1,
                maxReaderGetAttemptsPerSubscriptionOverride: null,
                CancellationToken.None);

        Assert.Single(result.CollectionWarnings, warning =>
            warning.StartsWith(AzureInventoryForensicCompletenessWarningCodes.ReaderGetBudgetExhausted, StringComparison.Ordinal));
        Assert.Equal(1, getCalls);
        Assert.Equal(2, result.Documents.Count);
    }

    [Fact]
    public async Task CollectAsync_emits_per_subscription_budget_warning_without_blocking_other_subscriptions()
    {
        const string thinListJson = """{"properties":{"provisioningState":"Succeeded"}}""";
        const string readerJson = """{"properties":{"provisioningState":"Succeeded","supportsHttpsTrafficOnly":true}}""";

        int getCalls = 0;
        StubHttpMessageHandler handler = new(_ =>
        {
            getCalls++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(readerJson, Encoding.UTF8, "application/json"),
            };
        });
        GetOnlyHostedAzureArmReadClient client = new(new HttpClient(handler), NullLogger<GetOnlyHostedAzureArmReadClient>.Instance);

        HostedAzureArmResourceRecord subA1 = CreateStorageRecord(
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1");
        HostedAzureArmResourceRecord subA2 = CreateStorageRecord(
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa2");
        HostedAzureArmResourceRecord subB1 = CreateStorageRecord(
            "/subscriptions/22222222-2222-2222-2222-222222222222/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sb1");

        HostedAzureArmResourceRecord[] resources = [subA1, subA2, subB1];
        Dictionary<string, string> listDocuments = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            listDocuments[resource.ResourceId] = thinListJson;
        }

        HostedAzureForensicArmResourceDocumentCollectResult result =
            await HostedAzureForensicArmResourceDocumentCollector.CollectAsync(
                client,
                "token",
                resources,
                listDocuments,
                NullLogger.Instance,
                maxReaderGetAttemptsOverride: null,
                maxReaderGetAttemptsPerSubscriptionOverride: 1,
                CancellationToken.None);

        Assert.Single(
            result.CollectionWarnings,
            warning =>
                warning.Equals(
                    $"{AzureInventoryForensicCompletenessWarningCodes.ReaderGetSubscriptionBudgetExhaustedPrefix}11111111-1111-1111-1111-111111111111",
                    StringComparison.Ordinal));
        Assert.DoesNotContain(
            result.CollectionWarnings,
            warning => warning.Contains("22222222-2222-2222-2222-222222222222", StringComparison.Ordinal));
        Assert.Equal(2, getCalls);

        AzureInventoryForensicArmResourceDocumentRow subBRow = Assert.Single(
            result.Documents,
            row => row.ResourceId.Contains("sb1", StringComparison.Ordinal));
        Assert.Equal(AzureInventoryForensicArmResourceDocumentCaptureSources.ReaderGet, subBRow.CaptureSource);
    }

    [Fact]
    public async Task Collect_build_zip_read_round_trips_forensic_row_with_redaction()
    {
        const string armId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string thinListJson = """{"properties":{"provisioningState":"Succeeded"}}""";
        const string readerJson =
            """{"type":"Microsoft.Storage/storageAccounts","properties":{"provisioningState":"Succeeded","supportsHttpsTrafficOnly":true,"primaryConnectionString":"secret-value"}}""";

        StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(readerJson, Encoding.UTF8, "application/json"),
        });
        GetOnlyHostedAzureArmReadClient client = new(new HttpClient(handler), NullLogger<GetOnlyHostedAzureArmReadClient>.Instance);

        HostedAzureForensicArmResourceDocumentCollectResult collected =
            await HostedAzureForensicArmResourceDocumentCollector.CollectAsync(
                client,
                "token",
                [CreateStorageRecord(armId)],
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [armId] = thinListJson },
                NullLogger.Instance,
                CancellationToken.None);

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            [],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            forensicArmResourceDocuments: collected.Documents);

        using MemoryStream stream = new(zipBytes);
        AzureExtractorPackageInventoryReadResult inventory = AzureExtractorPackageInventoryReader.TryReadFromZip(stream);

        Assert.True(inventory.Succeeded);
        string? document = Assert.Single(inventory.ForensicArmResourceDocuments).DocumentJson;
        Assert.Contains(AzureExtractorPackageSecretPathCatalog.Placeholder, document, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-value", document, StringComparison.Ordinal);
        Assert.Contains("supportsHttpsTrafficOnly", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Collect_build_zip_manifest_round_trips_subscription_budget_warning()
    {
        const string thinListJson = """{"properties":{"provisioningState":"Succeeded"}}""";
        const string readerJson = """{"properties":{"provisioningState":"Succeeded","supportsHttpsTrafficOnly":true}}""";
        const string subscriptionId = "11111111-1111-1111-1111-111111111111";

        StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(readerJson, Encoding.UTF8, "application/json"),
        });
        GetOnlyHostedAzureArmReadClient client = new(new HttpClient(handler), NullLogger<GetOnlyHostedAzureArmReadClient>.Instance);

        HostedAzureArmResourceRecord first = CreateStorageRecord(
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1");
        HostedAzureArmResourceRecord second = CreateStorageRecord(
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa2");

        HostedAzureForensicArmResourceDocumentCollectResult collected =
            await HostedAzureForensicArmResourceDocumentCollector.CollectAsync(
                client,
                "token",
                [first, second],
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    [first.ResourceId] = thinListJson,
                    [second.ResourceId] = thinListJson,
                },
                NullLogger.Instance,
                maxReaderGetAttemptsOverride: null,
                maxReaderGetAttemptsPerSubscriptionOverride: 1,
                CancellationToken.None);

        string expectedSubscriptionWarning =
            $"{AzureInventoryForensicCompletenessWarningCodes.ReaderGetSubscriptionBudgetExhaustedPrefix}{subscriptionId}";

        Assert.Contains(
            collected.CollectionWarnings,
            warning => warning.Equals(expectedSubscriptionWarning, StringComparison.Ordinal));

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            subscriptionId,
            [],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            forensicArmResourceDocuments: collected.Documents,
            collectionWarnings: collected.CollectionWarnings.ToList());

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using Stream manifestStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.Manifest)!.Open();
        using JsonDocument manifest = JsonDocument.Parse(manifestStream);

        JsonElement warnings = manifest.RootElement.GetProperty("warnings");
        bool found = false;

        foreach (JsonElement warning in warnings.EnumerateArray())
        {
            if (warning.GetString()?.Equals(expectedSubscriptionWarning, StringComparison.Ordinal) is true)
            {
                found = true;
                break;
            }
        }

        Assert.True(found, "package manifest must preserve per-subscription GET budget warnings (FND-194).");
    }

    private static HostedAzureArmResourceRecord CreateStorageRecord(string armId) =>
        new(
            "Microsoft.Storage/storageAccounts",
            armId,
            "sa",
            "eastus",
            null,
            new Dictionary<string, string>(),
            new Dictionary<string, object?>());

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}