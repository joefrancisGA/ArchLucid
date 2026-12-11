using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Integrations;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Integrations;

[Trait("Category", "Unit")]
public sealed class TenantItsmConnectorConnectionsListResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_connections_yields_empty_list_not_null()
    {
        const string json = """
            {
              "connections": null
            }
            """;

        TenantItsmConnectorConnectionsListResponse? response =
            JsonSerializer.Deserialize<TenantItsmConnectorConnectionsListResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Connections.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_empty_connections_array_round_trips()
    {
        const string json = """{"connections":[]}""";

        TenantItsmConnectorConnectionsListResponse? response =
            JsonSerializer.Deserialize<TenantItsmConnectorConnectionsListResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Connections.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_connections_property_throws()
    {
        const string json = """{}""";

        Action act = () =>
            JsonSerializer.Deserialize<TenantItsmConnectorConnectionsListResponse>(json, ContractJson.CamelCaseCompact);

        act.Should().Throw<JsonException>().WithMessage("*connections*");
    }

    [Fact]
    public void Deserialize_single_connection_preserves_provider_and_label()
    {
        const string json = """
            {
              "connections": [
                {
                  "tenantId": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
                  "provider": "ServiceNow",
                  "isConfigured": true,
                  "isEnabled": true,
                  "label": "Production CMDB",
                  "updatedUtc": "2026-05-19T12:00:00.000Z"
                }
              ]
            }
            """;

        TenantItsmConnectorConnectionsListResponse? response =
            JsonSerializer.Deserialize<TenantItsmConnectorConnectionsListResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Connections.Should().ContainSingle();
        response.Connections[0].Provider.Should().Be("ServiceNow");
        response.Connections[0].Label.Should().Be("Production CMDB");
        response.Connections[0].IsConfigured.Should().BeTrue();
        response.Connections[0].IsEnabled.Should().BeTrue();
    }
}
