using ArchLucid.Api.Auth.Models;
using ArchLucid.Api.Controllers.Admin;
using ArchLucid.Api.Services.Admin;
using ArchLucid.Contracts.Admin;
using ArchLucid.Core.Identity;

using FluentAssertions;

namespace ArchLucid.Api.Tests.Admin;

[Trait("Suite", "Core")]
public sealed class AuthConfigurationDiagnosticsComposerTests
{
    [Theory]
    [InlineData("""{"roleClaimName":"groups","mappings":null}""", false)]
    [InlineData("""{"roleClaimName":"groups"}""", false)]
    [InlineData("""{"roleClaimName":"groups","mappings":[{"idpValue":"operators","archLucidRole":"Operator"}]}""", true)]
    public void Compose_checks_persisted_mapping_presence_without_throwing(string mappingJson, bool expected)
    {
        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            new AdminOidcDiagnosticsResponse
            {
                AuthMode = "JwtBearer",
                ConfiguredAuthority = "https://idp.example/",
                ConfiguredAudience = "api",
            },
            new AdminSamlOperationalHealthResponse(),
            new ArchLucidSamlAuthOptions(),
            new TenantIdentityProviderConfigurationRecord
            {
                Protocol = TenantIdentityProtocol.Oidc,
                ClaimMappingJson = mappingJson,
            });

        response.TenantClaimMappingConfigured.Should().Be(expected);
        response.RoleClaimNameConfigured.Should().Be(expected);
        AuthConfigurationDiagnosticsComposer.HasBlockingMisconfiguration(response).Should().Be(!expected);
    }

    [Fact]
    public void Compose_JwtBearer_missing_authority_and_audience_emits_hints()
    {
        AdminOidcDiagnosticsResponse oidc = new()
        {
            AuthMode = "JwtBearer",
            DiscoveryAttempted = false,
            DiscoverySucceeded = false,
            DiscoveryError = "ArchLucidAuth:Authority is empty; cannot resolve OpenID Connect metadata.",
        };

        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            oidc,
            new AdminSamlOperationalHealthResponse { Saml2Enabled = false },
            new ArchLucidSamlAuthOptions(),
            tenantIdentityProvider: null);

        response.AudienceConfigured.Should().BeFalse();
        response.IssuerOrAuthorityConfigured.Should().BeFalse();
        response.MisconfigurationHints.Should().Contain(h => h.Contains("Authority", StringComparison.Ordinal));
        response.MisconfigurationHints.Should().Contain(h => h.Contains("Audience", StringComparison.Ordinal));
    }

    [Fact]
    public void Compose_JwtBearer_discovery_failure_surfaces_transport_error()
    {
        AdminOidcDiagnosticsResponse oidc = new()
        {
            AuthMode = "JwtBearer",
            ConfiguredAuthority = "https://idp.example/",
            ConfiguredAudience = "api://archlucid",
            DiscoveryAttempted = true,
            DiscoverySucceeded = false,
            DiscoveryError = "HTTP 404 when fetching OpenID configuration.",
        };

        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            oidc,
            new AdminSamlOperationalHealthResponse { Saml2Enabled = false },
            new ArchLucidSamlAuthOptions(),
            tenantIdentityProvider: null);

        response.OpenIdDiscoverySucceeded.Should().BeFalse();
        response.MisconfigurationHints.Should().Contain(h => h.Contains("404", StringComparison.Ordinal));
    }

    [Fact]
    public void Compose_Saml_enabled_without_issuer_or_role_sources_emits_hints()
    {
        AdminOidcDiagnosticsResponse oidc = new() { AuthMode = "JwtBearer", ConfiguredAudience = "api" };

        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            oidc,
            new AdminSamlOperationalHealthResponse { Saml2Enabled = true },
            new ArchLucidSamlAuthOptions { Enabled = true, Issuer = "", RoleClaimSources = [] },
            tenantIdentityProvider: null);

        response.SpEntityIdConfigured.Should().BeFalse();
        response.SamlRoleClaimSourcesConfigured.Should().BeFalse();
        response.MisconfigurationHints.Should().Contain(h => h.Contains("Saml2:Issuer", StringComparison.Ordinal));
        response.MisconfigurationHints.Should().Contain(h => h.Contains("RoleClaimSources", StringComparison.Ordinal));
    }

    [Fact]
    public void Compose_tenant_row_without_role_mapping_emits_wizard_hint()
    {
        AdminOidcDiagnosticsResponse oidc = new()
        {
            AuthMode = "JwtBearer",
            ConfiguredAuthority = "https://idp.example/",
            ConfiguredAudience = "api",
            DiscoveryAttempted = true,
            DiscoverySucceeded = true,
        };

        TenantIdentityProviderConfigurationRecord tenant = new()
        {
            TenantId = Guid.NewGuid(),
            Protocol = TenantIdentityProtocol.Oidc,
            IssuerUri = "https://idp.example/",
            MetadataXml = "<EntityDescriptor />",
            ClaimMappingJson = """{"RoleClaimName":"","Mappings":[]}""",
            KeyVaultSecretName = "kv-secret",
            UpdatedUtc = DateTimeOffset.UtcNow,
            UpdatedByActorId = "actor",
            IsActive = true,
        };

        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            oidc,
            new AdminSamlOperationalHealthResponse { Saml2Enabled = false },
            new ArchLucidSamlAuthOptions(),
            tenant);

        response.TenantClaimMappingConfigured.Should().BeFalse();
        response.TenantIdentityProviderProtocol.Should().Be("Oidc");
        response.MisconfigurationHints.Should().Contain(h => h.Contains("ClaimMappingJson", StringComparison.Ordinal));
    }

    [Fact]
    public void Compose_ApiKey_mode_returns_informational_hint_only()
    {
        AdminOidcDiagnosticsResponse oidc = new() { AuthMode = "ApiKey" };

        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            oidc,
            new AdminSamlOperationalHealthResponse(),
            new ArchLucidSamlAuthOptions(),
            tenantIdentityProvider: null);

        response.MisconfigurationHints.Should().ContainSingle(h => h.Contains("ApiKey", StringComparison.Ordinal));
        AuthConfigurationDiagnosticsComposer.HasBlockingMisconfiguration(response).Should().BeFalse();
    }

    [Fact]
    public void Compose_JwtBearer_discovery_without_jwks_uri_marks_jwks_unconfigured()
    {
        AdminOidcDiagnosticsResponse oidc = new()
        {
            AuthMode = "JwtBearer",
            ConfiguredAuthority = "https://idp.example/",
            ConfiguredAudience = "api://archlucid",
            DiscoveryAttempted = true,
            DiscoverySucceeded = true,
            JwksUri = null,
        };

        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            oidc,
            new AdminSamlOperationalHealthResponse { Saml2Enabled = false },
            new ArchLucidSamlAuthOptions(),
            tenantIdentityProvider: null);

        response.JwksConfigured.Should().BeFalse();
        response.MisconfigurationHints.Should().Contain(h => h.Contains("jwks_uri", StringComparison.OrdinalIgnoreCase));
        AuthConfigurationDiagnosticsComposer.HasBlockingMisconfiguration(response).Should().BeTrue();
    }

    [Fact]
    public void Compose_scim_provisioned_without_active_token_emits_informational_hint()
    {
        AdminOidcDiagnosticsResponse oidc = new()
        {
            AuthMode = "JwtBearer",
            ConfiguredAuthority = "https://idp.example/",
            ConfiguredAudience = "api",
            DiscoveryAttempted = true,
            DiscoverySucceeded = true,
            JwksUri = "https://idp.example/jwks",
        };

        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            oidc,
            new AdminSamlOperationalHealthResponse { Saml2Enabled = false },
            new ArchLucidSamlAuthOptions(),
            tenantIdentityProvider: null,
            new AuthConfigurationScimDiagnostics(ScimProvisioningConfigured: true, ScimBearerTokenActive: false));

        response.ScimProvisioningConfigured.Should().BeTrue();
        response.ScimBearerTokenActive.Should().BeFalse();
        response.MisconfigurationHints.Should().Contain(h => h.Contains("SCIM", StringComparison.Ordinal));
    }

    [Fact]
    public void HasBlockingMisconfiguration_returns_true_for_development_bypass()
    {
        AdminAuthConfigurationDiagnosticsResponse response = new() { AuthMode = "DevelopmentBypass" };

        AuthConfigurationDiagnosticsComposer.HasBlockingMisconfiguration(response).Should().BeTrue();
    }

    [Fact]
    public void Compose_beta_readiness_gaps_emit_hints_and_block_jwt_bearer()
    {
        AdminOidcDiagnosticsResponse oidc = new()
        {
            AuthMode = "JwtBearer",
            ConfiguredAuthority = "https://idp.example/",
            ConfiguredAudience = "api://archlucid",
            DiscoveryAttempted = true,
            DiscoverySucceeded = true,
            JwksUri = "https://idp.example/jwks",
        };

        AdminAuthConfigurationDiagnosticsResponse response = AuthConfigurationDiagnosticsComposer.Compose(
            oidc,
            new AdminSamlOperationalHealthResponse { Saml2Enabled = false },
            new ArchLucidSamlAuthOptions(),
            tenantIdentityProvider: null,
            scimDiagnostics: null,
            operatorBaseUrlConfigured: false,
            localTrialIdentityConfigured: false);

        response.OperatorBaseUrlConfigured.Should().BeFalse();
        response.LocalTrialIdentityConfigured.Should().BeFalse();
        response.MisconfigurationHints.Should().Contain(h => h.Contains("OperatorBaseUrl", StringComparison.Ordinal));
        response.MisconfigurationHints.Should().Contain(h => h.Contains("LocalIdentity", StringComparison.Ordinal));
        AuthConfigurationDiagnosticsComposer.HasBlockingMisconfiguration(response).Should().BeTrue();
    }
}
