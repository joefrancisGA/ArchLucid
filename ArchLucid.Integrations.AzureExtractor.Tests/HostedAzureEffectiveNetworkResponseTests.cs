using System.Net;
using System.Net.Http;
using System.Text;

using ArchLucid.Core.AzureExtractor;

using Microsoft.Extensions.Logging.Abstractions;

using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class HostedAzureEffectiveNetworkResponseTests
{
    private const string NicId =
        "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1";
    private const string NsgId =
        "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Network/networkSecurityGroups/nsg1";
    private const string RouteId =
        "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Network/routeTables/route1";

    [Theory]
    [InlineData("[]", "{\"id\":\"" + RouteId + "\"}", null, RouteId)]
    [InlineData("{\"value\":[null,{\"networkSecurityGroup\":{\"id\":\"" + NsgId + "\"}}]}", "{}",
        NsgId, null)]
    [InlineData("{\"value\":[{\"networkSecurityGroup\":{\"id\":\"" + NsgId + "\"}}]}", "null",
        NsgId, null)]
    [InlineData("{\"value\":[{\"networkSecurityGroup\":{\"id\":\"" + NsgId + "\"}}]}",
        "{\"id\":\"" + RouteId + "\"}", NsgId, RouteId)]
    public async Task Collects_valid_evidence_when_the_other_response_or_row_has_an_unexpected_shape(
        string nsgJson, string routeJson, string? expectedNsgId, string? expectedRouteId)
    {
        using HttpClient http = new(new EffectiveControlResponseHandler(nsgJson, routeJson));
        HostedAzureManagementPostReadClient client = new(
            http, NullLogger<HostedAzureManagementPostReadClient>.Instance);

        IReadOnlyList<HostedAzureArmEffectiveNetworkControlRecord> rows =
            await client.ListEffectiveNetworkControlsForNicAsync("fixture-token", NicId, CancellationToken.None);

        Assert.Equal(2, rows.Count);
        AssertEvidence(rows[0], AzureInventoryEffectiveNetworkControlKind.EffectiveNsg, expectedNsgId);
        AssertEvidence(rows[1], AzureInventoryEffectiveNetworkControlKind.EffectiveRoutes, expectedRouteId);
    }

    private static void AssertEvidence(
        HostedAzureArmEffectiveNetworkControlRecord row, string kind, string? expectedId)
    {
        Assert.Equal(kind, row.Kind);
        Assert.Equal(expectedId, row.EffectiveResourceId);
        if (expectedId is null)
        {
            Assert.Equal(AzureInventoryEffectiveNetworkControlCollectionStatus.Skipped, row.CollectionStatus);
            Assert.Null(row.PayloadHashSha256);
        }
        else
        {
            Assert.Equal(AzureInventoryEffectiveNetworkControlCollectionStatus.Succeeded, row.CollectionStatus);
            Assert.NotNull(row.PayloadHashSha256);
        }
    }

    private sealed class EffectiveControlResponseHandler(string nsgJson, string routeJson) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.AbsolutePath;
            string json = path.EndsWith("/effectiveNetworkSecurityGroups", StringComparison.Ordinal)
                ? nsgJson
                : path.EndsWith("/effectiveRouteTable", StringComparison.Ordinal)
                    ? routeJson
                    : throw new InvalidOperationException("Unexpected effective control operation.");

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }
}
