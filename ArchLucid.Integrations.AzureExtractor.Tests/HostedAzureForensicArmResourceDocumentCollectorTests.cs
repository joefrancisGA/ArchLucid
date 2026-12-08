using System.Net;
using System.Text;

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

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}