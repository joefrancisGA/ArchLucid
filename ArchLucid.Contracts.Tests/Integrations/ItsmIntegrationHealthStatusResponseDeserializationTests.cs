using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Integrations;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Integrations;

[Trait("Category", "Unit")]
public sealed class ItsmIntegrationHealthStatusResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_provider_probes_yields_non_null_defaults()
    {
        const string json = """
            {
              "jira": null,
              "serviceNow": null
            }
            """;

        ItsmIntegrationHealthStatusResponse? response =
            JsonSerializer.Deserialize<ItsmIntegrationHealthStatusResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Jira.Should().NotBeNull();
        response.ServiceNow.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_null_status_yields_empty_string_not_null()
    {
        const string json = """
            {
              "status": null,
              "nativeEnabled": false
            }
            """;

        ItsmIntegrationHealthStatusResponse? response =
            JsonSerializer.Deserialize<ItsmIntegrationHealthStatusResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Status.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_health_preserves_unreachable_and_unknown_separately()
    {
        const string json = """
            {
              "nativeEnabled": true,
              "jira": {"locallyConfigured": true, "reachable": false, "summary": "Probe did not reach Jira"},
              "serviceNow": {"locallyConfigured": false, "reachable": null, "summary": "Not configured"}
            }
            """;

        ItsmIntegrationHealthStatusResponse response =
            JsonSerializer.Deserialize<ItsmIntegrationHealthStatusResponse>(json, ContractJson.CamelCaseCompact)!;

        response.NativeEnabled.Should().BeTrue();
        response.Jira.LocallyConfigured.Should().BeTrue();
        response.Jira.Reachable.Should().BeFalse();
        response.Jira.Summary.Should().Be("Probe did not reach Jira");
        response.ServiceNow.LocallyConfigured.Should().BeFalse();
        response.ServiceNow.Reachable.Should().BeNull();
        response.ServiceNow.Summary.Should().Be("Not configured");
    }
}
