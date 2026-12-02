using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;

using ArchLucid.Core.Security;

namespace ArchLucid.Core.Auth.Saml;

/// <summary>Parses SAML 2.0 IdP metadata for SSO wizard discovery (issuer, signing certs, suggested claim names).</summary>
public static class SamlMetadataDiscoveryParser
{
    private static readonly XNamespace SamlMetadataNs = "urn:oasis:names:tc:SAML:2.0:metadata";
    private static readonly XNamespace DsNs = "http://www.w3.org/2000/09/xmldsig#";

    private static readonly IReadOnlyList<string> DefaultClaimNames = Array.AsReadOnly<string>(
    [
        "groups",
        "roles",
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role",
        "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/role",
        "memberOf"
    ]);

    public static SamlMetadataDiscoveryResult Parse(string xml, TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(xml))
            throw new ArgumentException("SAML metadata XML is required.", nameof(xml));

        XDocument document = XDocument.Parse(xml, LoadOptions.None);
        XElement? root = document.Root;

        if (root is null)
            throw new InvalidOperationException("SAML metadata document has no root element.");

        XElement entity = ResolveSingleEntityDescriptor(root);
        string? issuer = entity.Attribute("entityID")?.Value?.Trim();

        if (string.IsNullOrWhiteSpace(issuer))
            throw new InvalidOperationException("SAML metadata is missing entityID (issuer).");

        TimeProvider clock = timeProvider ?? TimeProvider.System;
        List<string> thumbprints = ExtractSigningCertificateThumbprints(entity, clock);

        return new SamlMetadataDiscoveryResult
        {
            IssuerUri = issuer,
            SigningCertificateThumbprints = thumbprints,
            AvailableClaimNames = DefaultClaimNames
        };
    }

    private static List<string> ExtractSigningCertificateThumbprints(XElement entity, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(timeProvider);

        List<string> thumbprints = [];

        foreach (XElement idpDescriptor in entity.Descendants(SamlMetadataNs + "IDPSSODescriptor"))
        {

            foreach (XElement keyDescriptor in idpDescriptor.Elements(SamlMetadataNs + "KeyDescriptor"))
            {

                if (!IsSigningKeyDescriptor(keyDescriptor))
                    continue;

                foreach (XElement certElement in keyDescriptor.Descendants(DsNs + "X509Certificate"))
                {
                    string? thumbprint = TryReadCurrentSigningThumbprint(certElement, timeProvider);

                    if (string.IsNullOrWhiteSpace(thumbprint)
                        || thumbprints.Contains(thumbprint, StringComparer.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    thumbprints.Add(thumbprint.ToUpperInvariant());
                }
            }
        }

        return thumbprints;
    }

    private static bool IsSigningKeyDescriptor(XElement keyDescriptor)
    {
        XAttribute? use = keyDescriptor.Attribute("use");

        return use is null
               || string.Equals(use.Value, "signing", StringComparison.OrdinalIgnoreCase);
    }

    private static string? TryReadCurrentSigningThumbprint(XElement certElement, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(certElement);
        ArgumentNullException.ThrowIfNull(timeProvider);

        string? base64 = certElement.Value?.Trim();

        if (string.IsNullOrWhiteSpace(base64))
            return null;

        try
        {
            using X509Certificate2 certificate = CertificateInspection.LoadBase64Certificate(base64);

            // Preserve the SAML binder's inclusive validity window without adding a trust check.
            if (CertificateInspection.GetTimeValidity(certificate, timeProvider.GetUtcNow())
                != CertificateTimeValidity.Current)
                return null;

            string thumbprint = certificate.Thumbprint ?? string.Empty;

            return string.IsNullOrWhiteSpace(thumbprint) ? null : thumbprint;
        }
        catch (FormatException)
        {
            return null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static XElement ResolveSingleEntityDescriptor(XElement root)
    {
        XName entityName = SamlMetadataNs + "EntityDescriptor";

        if (root.Name == entityName)
            return root;

        // SAML metadata's document element is EntityDescriptor or EntitiesDescriptor.
        // A one-IdP export still puts entityID on the nested EntityDescriptor.
        List<XElement> entities = root.Descendants(entityName).ToList();

        if (entities.Count == 1)
            return entities[0];

        if (entities.Count == 0)
            throw new InvalidOperationException("SAML metadata is missing entityID (issuer).");

        throw new InvalidOperationException(
            "SAML metadata contains more than one EntityDescriptor; publish a single-entity metadata document.");
    }
}

/// <summary>Structured SAML metadata discovery output for the SSO wizard.</summary>
public sealed class SamlMetadataDiscoveryResult
{
    public string IssuerUri { get; init; } = string.Empty;

    public IReadOnlyList<string> SigningCertificateThumbprints { get; init; } = [];

    public IReadOnlyList<string> AvailableClaimNames { get; init; } = [];
}
