using System.Text.Json;

using ArchLucid.Contracts.Admin;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Admin;

[Trait("Category", "Unit")]
public sealed class AdminAuthConfigurationDiagnosticsResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_misconfiguration_hints_yields_empty_list_not_null()
    {
        const string json = """
            {
              "authMode": "JwtBearer",
              "misconfigurationHints": null
            }
            """;

        AdminAuthConfigurationDiagnosticsResponse? response =
            JsonSerializer.Deserialize<AdminAuthConfigurationDiagnosticsResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.AuthMode.Should().Be("JwtBearer");
        response.MisconfigurationHints.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_hints_and_optional_flags_use_defaults()
    {
        const string json = "{}";

        AdminAuthConfigurationDiagnosticsResponse? response =
            JsonSerializer.Deserialize<AdminAuthConfigurationDiagnosticsResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.AuthMode.Should().BeEmpty();
        response.MisconfigurationHints.Should().NotBeNull().And.BeEmpty();
        response.AudienceConfigured.Should().BeFalse();
        response.Saml2Enabled.Should().BeFalse();
        response.OperatorBaseUrlConfigured.Should().BeFalse();
        response.LocalTrialIdentityConfigured.Should().BeFalse();
        // Nullable flags stay null when the payload omits them; they are not coerced to false.
        response.OpenIdDiscoverySucceeded.Should().BeNull();
        response.SpEntityIdConfigured.Should().BeNull();
        response.SamlRoleClaimSourcesConfigured.Should().BeNull();
        response.TenantClaimMappingConfigured.Should().BeNull();
        response.TenantIdentityProviderProtocol.Should().BeNull();
        response.JwksConfigured.Should().BeNull();
        response.ScimProvisioningConfigured.Should().BeNull();
        response.ScimBearerTokenActive.Should().BeNull();
        response.RoleClaimNameConfigured.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_auth_flags_and_hint_order()
    {
        const string json = """
            {
              "authMode": "JwtBearer",
              "audienceConfigured": true,
              "issuerOrAuthorityConfigured": true,
              "openIdDiscoverySucceeded": false,
              "saml2Enabled": true,
              "spEntityIdConfigured": true,
              "samlRoleClaimSourcesConfigured": false,
              "tenantClaimMappingConfigured": true,
              "tenantIdentityProviderProtocol": "oidc",
              "jwksConfigured": true,
              "scimProvisioningConfigured": true,
              "scimBearerTokenActive": false,
              "roleClaimNameConfigured": true,
              "misconfigurationHints": [
                "audience-missing",
                "jwks-unreachable"
              ],
              "operatorBaseUrlConfigured": true,
              "localTrialIdentityConfigured": false
            }
            """;

        AdminAuthConfigurationDiagnosticsResponse? response =
            JsonSerializer.Deserialize<AdminAuthConfigurationDiagnosticsResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.AuthMode.Should().Be("JwtBearer");
        response.AudienceConfigured.Should().BeTrue();
        response.IssuerOrAuthorityConfigured.Should().BeTrue();
        response.OpenIdDiscoverySucceeded.Should().BeFalse();
        response.Saml2Enabled.Should().BeTrue();
        response.SpEntityIdConfigured.Should().BeTrue();
        response.SamlRoleClaimSourcesConfigured.Should().BeFalse();
        response.TenantClaimMappingConfigured.Should().BeTrue();
        response.TenantIdentityProviderProtocol.Should().Be("oidc");
        response.JwksConfigured.Should().BeTrue();
        response.ScimProvisioningConfigured.Should().BeTrue();
        response.ScimBearerTokenActive.Should().BeFalse();
        response.RoleClaimNameConfigured.Should().BeTrue();
        response.OperatorBaseUrlConfigured.Should().BeTrue();
        response.LocalTrialIdentityConfigured.Should().BeFalse();
        response.MisconfigurationHints.Should().Equal("audience-missing", "jwks-unreachable");
    }

    [Fact]
    public void Deserialize_round_trips_auth_flags_and_hints()
    {
        const string json = """
            {
              "authMode": "JwtBearer",
              "audienceConfigured": true,
              "issuerOrAuthorityConfigured": true,
              "openIdDiscoverySucceeded": false,
              "saml2Enabled": true,
              "spEntityIdConfigured": true,
              "samlRoleClaimSourcesConfigured": false,
              "tenantClaimMappingConfigured": true,
              "tenantIdentityProviderProtocol": "oidc",
              "jwksConfigured": true,
              "scimProvisioningConfigured": true,
              "scimBearerTokenActive": false,
              "roleClaimNameConfigured": true,
              "misconfigurationHints": [
                "audience-missing",
                "jwks-unreachable"
              ],
              "operatorBaseUrlConfigured": true,
              "localTrialIdentityConfigured": false
            }
            """;

        AdminAuthConfigurationDiagnosticsResponse? response =
            JsonSerializer.Deserialize<AdminAuthConfigurationDiagnosticsResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        AdminAuthConfigurationDiagnosticsResponse? restored =
            JsonSerializer.Deserialize<AdminAuthConfigurationDiagnosticsResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.AuthMode.Should().Be(response!.AuthMode);
        restored.AudienceConfigured.Should().Be(response.AudienceConfigured);
        restored.OpenIdDiscoverySucceeded.Should().Be(response.OpenIdDiscoverySucceeded);
        restored.Saml2Enabled.Should().Be(response.Saml2Enabled);
        restored.TenantIdentityProviderProtocol.Should().Be(response.TenantIdentityProviderProtocol);
        restored.ScimBearerTokenActive.Should().Be(response.ScimBearerTokenActive);
        restored.OperatorBaseUrlConfigured.Should().Be(response.OperatorBaseUrlConfigured);
        restored.LocalTrialIdentityConfigured.Should().Be(response.LocalTrialIdentityConfigured);
        restored.MisconfigurationHints.Should().Equal(response.MisconfigurationHints);
    }
}
