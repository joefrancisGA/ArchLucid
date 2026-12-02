using System.Net;

using ArchLucid.Core.AzureExtractor;

using Microsoft.Extensions.Logging.Abstractions;

using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class HostedAzureInventoryMessagingAssociationCollectorTests
{
    private const string NamespaceId =
        "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.ServiceBus/namespaces/sample";

    [Theory]
    [InlineData("queues", true)]
    [InlineData("queues", false)]
    [InlineData("topics", true)]
    public async Task CollectAsync_keeps_sibling_collection_and_marks_failed_listing_incomplete(
        string failedSegment, bool transportError)
    {
        using HttpClient http = new(new FixtureHandler(failedSegment, transportError));
        GetOnlyHostedAzureArmReadClient client = new(http, NullLogger<GetOnlyHostedAzureArmReadClient>.Instance);
        HostedAzureArmResourceRecord resource = new(
            "Microsoft.ServiceBus/namespaces", NamespaceId, "sample", "eastus", null, null,
            new Dictionary<string, object?>());

        HostedAzureInventoryMessagingAssociationCollectResult result =
            await HostedAzureInventoryMessagingAssociationCollector.CollectAsync(
                client, "fixture-token", [resource], NullLogger.Instance, CancellationToken.None);

        AzureInventoryMessagingAssociationRow row = Assert.Single(result.Associations);
        Assert.Equal(
            failedSegment == "queues"
                ? AzureInventoryMessagingAssociationTypes.ServiceBusTopic
                : AzureInventoryMessagingAssociationTypes.ServiceBusQueue,
            row.ChildType);
        Assert.Contains(AzureInventoryPaasChildCompletenessWarningCodes.PartialChildEnumeration, result.CollectionWarnings);
    }

    private sealed class FixtureHandler(string failedSegment, bool transportError) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.AbsolutePath;
            string segment = path.EndsWith("/queues", StringComparison.Ordinal) ? "queues" : "topics";
            if (segment == failedSegment)
            {
                if (transportError)
                    return Task.FromException<HttpResponseMessage>(new HttpRequestException("Fixture list failed"));

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""
                    { "value": [{ "id": "{{NamespaceId}}/{{segment}}/child", "name": "child" }] }
                    """),
            });
        }
    }
}
