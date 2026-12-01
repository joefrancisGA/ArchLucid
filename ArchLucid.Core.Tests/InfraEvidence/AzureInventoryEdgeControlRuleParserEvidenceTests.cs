using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AzureInventoryEdgeControlRuleParserEvidenceTests
{
    private const string BackendResourceId =
        "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/sample/providers/Microsoft.Web/sites/sample-api";

    private const string MatchingGatewayPools =
        """[{"backendAddresses":[{"fqdn":"sample-api"}]}]""";

    private const string PublicGatewayFrontends =
        """[{"publicIPAddress":{"id":"/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/sample/providers/Microsoft.Network/publicIPAddresses/sample-ip"}}]""";

    [Theory]
    [InlineData(null, AzureInventoryNetworkEdgeControlDecision.Unknown)]
    [InlineData("[", AzureInventoryNetworkEdgeControlDecision.Unknown)]
    [InlineData("{}", AzureInventoryNetworkEdgeControlDecision.Unknown)]
    [InlineData("[]", AzureInventoryNetworkEdgeControlDecision.Deny)]
    [InlineData("""[{"backendAddresses":[{"fqdn":"another-service"}]}]""", AzureInventoryNetworkEdgeControlDecision.Deny)]
    [InlineData(MatchingGatewayPools, AzureInventoryNetworkEdgeControlDecision.Allow)]
    public void Application_gateway_distinguishes_unreadable_pools_from_valid_negative_evidence(
        string? backendPools,
        AzureInventoryNetworkEdgeControlDecision expected)
    {
        Dictionary<string, string> properties = new()
        {
            [AzureInventoryApplicationGatewayEdgeControlRuleParser.FrontendIpConfigurationsPropertyKey] =
                PublicGatewayFrontends,
        };

        if (backendPools is not null)
            properties[AzureInventoryApplicationGatewayEdgeControlRuleParser.BackendAddressPoolsPropertyKey] = backendPools;

        Assert.Equal(expected,
            AzureInventoryApplicationGatewayEdgeControlRuleParser.EvaluateBackendExposure(properties, BackendResourceId));
    }

    [Fact]
    public void Application_gateway_preserves_unknown_for_matching_pool_without_public_frontend()
    {
        Dictionary<string, string> properties = new()
        {
            [AzureInventoryApplicationGatewayEdgeControlRuleParser.BackendAddressPoolsPropertyKey] = MatchingGatewayPools,
            [AzureInventoryApplicationGatewayEdgeControlRuleParser.FrontendIpConfigurationsPropertyKey] = "[]",
        };

        Assert.Equal(AzureInventoryNetworkEdgeControlDecision.Unknown,
            AzureInventoryApplicationGatewayEdgeControlRuleParser.EvaluateBackendExposure(properties, BackendResourceId));
    }

    [Theory]
    [InlineData(null, AzureInventoryNetworkEdgeControlDecision.Unknown)]
    [InlineData("[", AzureInventoryNetworkEdgeControlDecision.Unknown)]
    [InlineData("{}", AzureInventoryNetworkEdgeControlDecision.Unknown)]
    [InlineData("[]", AzureInventoryNetworkEdgeControlDecision.Deny)]
    [InlineData("""[{"origins":[{"hostName":"another-service"}]}]""", AzureInventoryNetworkEdgeControlDecision.Deny)]
    [InlineData("""[{"origins":[{"hostName":"sample-api"}]}]""", AzureInventoryNetworkEdgeControlDecision.Allow)]
    public void Front_door_distinguishes_unreadable_origin_groups_from_valid_negative_evidence(
        string? originGroups,
        AzureInventoryNetworkEdgeControlDecision expected)
    {
        Dictionary<string, string> properties = new();

        if (originGroups is not null)
            properties[AzureInventoryFrontDoorEdgeControlRuleParser.OriginGroupsPropertyKey] = originGroups;

        Assert.Equal(expected,
            AzureInventoryFrontDoorEdgeControlRuleParser.EvaluateOriginExposure(properties, BackendResourceId));
    }
}
