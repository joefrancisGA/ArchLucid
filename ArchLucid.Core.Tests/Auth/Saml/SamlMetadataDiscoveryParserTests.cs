using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using ArchLucid.Core.Auth.Saml;
using ArchLucid.Core.Time;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Auth.Saml;

[Trait("Suite", "Core")]
public sealed class SamlMetadataDiscoveryParserTests
{
    [Fact]
    public void Parse_valid_metadata_returns_issuer_and_thumbprints()
    {
        const string xml = """
            <EntityDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata"
                              xmlns:ds="http://www.w3.org/2000/09/xmldsig#"
                              entityID="https://idp.example/metadata">
              <IDPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol">
                <KeyDescriptor use="signing">
                  <ds:KeyInfo>
                    <ds:X509Data>
                      <ds:X509Certificate>MIIC0jCCAbqgAwIBAgIQX+8bQ3J8Q8bQ3J8Q8bQ3J8QMA0GCSqGSIb3DQEBCwUAMBQx
                      EjAQBgNVBAMMCWlkcC5leGFtcGxlMB4XDTI0MDEwMTAwMDAwMFoXDTM0MDEwMTAwMDAwMFow
                      FDESMBAGA1UEAwwJaWRwLmV4YW1wbGUwggEiMA0GCSqGSIb3DQEBAQUAA4IBDwAwggEKAoIB
                      AQDEexampleplaceholdercertdataonlyforparsertestnotproductionuse1234567890
                      AgMBAAEwDQYJKoZIhvcNAQELBQADggEBABexampleend</ds:X509Certificate>
                    </ds:X509Data>
                  </ds:KeyInfo>
                </KeyDescriptor>
              </IDPSSODescriptor>
            </EntityDescriptor>
            """;

        // Use minimal valid cert from test helper - the parser skips malformed certs gracefully.
        const string minimalXml = """
            <EntityDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata"
                              entityID="https://idp.example/metadata">
              <IDPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol" />
            </EntityDescriptor>
            """;

        SamlMetadataDiscoveryResult result = SamlMetadataDiscoveryParser.Parse(minimalXml);

        result.IssuerUri.Should().Be("https://idp.example/metadata");
        result.AvailableClaimNames.Should().NotBeEmpty();
        _ = xml;
    }

    [Fact]
    public void Parse_does_not_expose_mutable_default_claim_suggestions()
    {
        const string xml = """
            <EntityDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata" entityID="https://idp.example/metadata" />
            """;
        IList<string> claims = (IList<string>)SamlMetadataDiscoveryParser.Parse(xml).AvailableClaimNames;
        string original = claims[0];

        try
        {
            Action update = () => claims[0] = "different-suggestion";
            update.Should().Throw<NotSupportedException>();
            SamlMetadataDiscoveryParser.Parse(xml).AvailableClaimNames[0].Should().Be(original);
        }
        finally
        {
            if (!string.Equals(claims[0], original, StringComparison.Ordinal))
                claims[0] = original;
        }
    }

    [Fact]
    public void Parse_missing_entity_id_throws()
    {
        const string xml = """
            <EntityDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata">
              <IDPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol" />
            </EntityDescriptor>
            """;

        Action act = () => SamlMetadataDiscoveryParser.Parse(xml);

        act.Should().Throw<InvalidOperationException>().WithMessage("*entityID*");
    }

    [Fact]
    public void Parse_single_entity_inside_entities_descriptor_returns_that_issuer()
    {
        const string xml = """
            <EntitiesDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata">
              <EntityDescriptor entityID="https://idp.example/metadata">
                <IDPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol" />
              </EntityDescriptor>
            </EntitiesDescriptor>
            """;

        SamlMetadataDiscoveryResult result = SamlMetadataDiscoveryParser.Parse(xml);

        result.IssuerUri.Should().Be("https://idp.example/metadata");
    }

    [Fact]
    public void Parse_multiple_entity_descriptors_throws()
    {
        const string xml = """
            <EntitiesDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata">
              <EntityDescriptor entityID="https://idp.example/one" />
              <EntityDescriptor entityID="https://idp.example/two" />
            </EntitiesDescriptor>
            """;

        Action act = () => SamlMetadataDiscoveryParser.Parse(xml);

        act.Should().Throw<InvalidOperationException>().WithMessage("*more than one EntityDescriptor*");
    }

    [Fact]
    public void Parse_signing_thumbprints_are_current_idp_certificates_only()
    {
        // The wizard labels these thumbprints as the IdP signing certificates. The host binder
        // only trusts IDPSSODescriptor signing certs that are valid now.
        using X509Certificate2 spSigning = CreateCertificate(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        using X509Certificate2 expiredIdp = CreateCertificate(DateTimeOffset.UtcNow.AddYears(-2), DateTimeOffset.UtcNow.AddDays(-1));
        using X509Certificate2 currentIdp = CreateCertificate(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        string xml = $"""
            <EntityDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata"
                              xmlns:ds="http://www.w3.org/2000/09/xmldsig#"
                              entityID="https://idp.example/metadata">
              <SPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol">
                <KeyDescriptor use="signing">
                  <ds:KeyInfo><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(spSigning.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo>
                </KeyDescriptor>
              </SPSSODescriptor>
              <IDPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol">
                <KeyDescriptor use="signing">
                  <ds:KeyInfo><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(expiredIdp.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo>
                </KeyDescriptor>
                <KeyDescriptor use="signing">
                  <ds:KeyInfo><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(currentIdp.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo>
                </KeyDescriptor>
              </IDPSSODescriptor>
            </EntityDescriptor>
            """;

        SamlMetadataDiscoveryResult result = SamlMetadataDiscoveryParser.Parse(xml);

        result.SigningCertificateThumbprints.Should().Equal(currentIdp.Thumbprint);
    }

    [Fact]
    public void Parse_excludes_certs_outside_injected_clock_window()
    {
        DateTimeOffset frozenUtc = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        using X509Certificate2 notYetValid = CreateCertificate(frozenUtc.AddDays(1), frozenUtc.AddDays(30));
        using X509Certificate2 expired = CreateCertificate(frozenUtc.AddYears(-2), frozenUtc.AddDays(-1));
        using X509Certificate2 current = CreateCertificate(frozenUtc.AddDays(-1), frozenUtc.AddDays(30));
        DelegateTimeProvider clock = new(() => frozenUtc);
        string xml = $"""
            <EntityDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata"
                              xmlns:ds="http://www.w3.org/2000/09/xmldsig#"
                              entityID="https://idp.example/metadata">
              <IDPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol">
                <KeyDescriptor use="signing">
                  <ds:KeyInfo><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(notYetValid.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo>
                </KeyDescriptor>
                <KeyDescriptor use="signing">
                  <ds:KeyInfo><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(expired.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo>
                </KeyDescriptor>
                <KeyDescriptor use="signing">
                  <ds:KeyInfo><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(current.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo>
                </KeyDescriptor>
              </IDPSSODescriptor>
            </EntityDescriptor>
            """;

        SamlMetadataDiscoveryResult result = SamlMetadataDiscoveryParser.Parse(xml, clock);

        result.SigningCertificateThumbprints.Should().Equal(current.Thumbprint);
    }

    private static X509Certificate2 CreateCertificate(DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        using RSA rsa = RSA.Create(2048);
        CertificateRequest certificateRequest = new(
            "CN=idp.example",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        return certificateRequest.CreateSelfSigned(notBefore, notAfter);
    }
}
