using System.Net;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd191LogicAppCompanionCollectorTests
{
    [Fact]
    public async Task CollectAsync_reads_workflow_connections_when_arm_returns_body()
    {
        string fixtureJson = InventoryFloorAssuranceFixtureReader.ReadText(
            "inventory-floor",
            "fnd191-logic-app-workflow-reader-get.json");

        using JsonDocument fixture = JsonDocument.Parse(fixtureJson);
        string workflowResourceId = fixture.RootElement.GetProperty("workflowResourceId").GetString()!;
        string workflowName = fixture.RootElement.GetProperty("workflowName").GetString()!;
        string workflowBody = fixture.RootElement.GetProperty("document").GetRawText();

        StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(workflowBody, Encoding.UTF8, "application/json"),
        });

        GetOnlyHostedAzureArmReadClient client = new(
            new HttpClient(handler),
            NullLogger<GetOnlyHostedAzureArmReadClient>.Instance);

        HostedAzureArmResourceRecord workflow = new(
            ResourceType: "Microsoft.Logic/workflows",
            ResourceId: workflowResourceId,
            Name: workflowName,
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>());

        HostedAzureInventoryLogicAppConnectionCollectResult result =
            await HostedAzureInventoryLogicAppConnectionCollector.CollectAsync(
                client,
                "token",
                [workflow],
                NullLogger.Instance,
                CancellationToken.None);

        result.Connections.Should().ContainSingle(row =>
            row.ConnectionName == "office365"
            && row.ConnectionResourceId
                == "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Web/connections/office365");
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