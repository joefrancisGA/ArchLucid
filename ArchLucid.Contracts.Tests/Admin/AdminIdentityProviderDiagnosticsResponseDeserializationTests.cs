using System.Text.Json;

using ArchLucid.Contracts.Admin;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Admin;

[Trait("Category", "Unit")]
public sealed class AdminIdentityProviderDiagnosticsResponseDeserializationTests
{
    private const string PopulatedDiagnosticsJson = """
        {
          "oidc": { "status": "Healthy", "summary": "Discovery document returned 200" },
          "saml": { "status": "Degraded", "summary": "Metadata endpoint timed out" }
        }
        """;

    [Fact]
    public void Deserialize_null_idp_probes_yields_non_null_defaults()
    {
        const string json = """
            {
              "oidc": null,
              "saml": null
            }
            """;

        AdminIdentityProviderDiagnosticsResponse? response =
            JsonSerializer.Deserialize<AdminIdentityProviderDiagnosticsResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Oidc.Should().NotBeNull();
        response.Saml.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_omitted_idp_probes_keep_not_applicable_defaults()
    {
        const string json = "{}";

        AdminIdentityProviderDiagnosticsResponse? response =
            JsonSerializer.Deserialize<AdminIdentityProviderDiagnosticsResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call init setters, so the field initializers stay in place.
        AssertNotApplicableProbe(response!.Oidc);
        AssertNotApplicableProbe(response.Saml);
    }

    [Fact]
    public void Deserialize_round_trips_populated_idp_probes()
    {
        AdminIdentityProviderDiagnosticsResponse? response =
            JsonSerializer.Deserialize<AdminIdentityProviderDiagnosticsResponse>(
                PopulatedDiagnosticsJson,
                ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        AdminIdentityProviderDiagnosticsResponse? restored =
            JsonSerializer.Deserialize<AdminIdentityProviderDiagnosticsResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.Oidc.Status.Should().Be(IdentityProviderDiagnosticsHealthStatus.Healthy);
        restored.Oidc.Summary.Should().Be("Discovery document returned 200");
        restored.Saml.Status.Should().Be(IdentityProviderDiagnosticsHealthStatus.Degraded);
        restored.Saml.Summary.Should().Be("Metadata endpoint timed out");
    }

    private static void AssertNotApplicableProbe(AdminIdentityProviderHealthProbe probe)
    {
        probe.Should().NotBeNull();
        probe.Status.Should().Be(IdentityProviderDiagnosticsHealthStatus.NotApplicable);
        probe.Summary.Should().BeEmpty();
    }
}
