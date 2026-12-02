using System.Security.Cryptography.X509Certificates;

namespace ArchLucid.Core.Security;

/// <summary>The leaf's date-window status, independent of its purpose and trust.</summary>
public enum CertificateTimeValidity
{
    Unknown,
    Current,
    NotYetValid,
    Expired
}

internal static class CertificateInspection
{
    internal static X509Certificate2 LoadBase64Certificate(string value) =>
        X509CertificateLoader.LoadCertificate(
            Convert.FromBase64String(new string(value.Where(static c => !char.IsWhiteSpace(c)).ToArray())));

    internal static CertificateTimeValidity GetTimeValidity(X509Certificate2 certificate, DateTimeOffset atUtc)
    {
        // X509 dates are local wall-clock values. Convert them without shifting the inclusive window.
        if (atUtc < new DateTimeOffset(certificate.NotBefore.ToUniversalTime(), TimeSpan.Zero))
            return CertificateTimeValidity.NotYetValid;

        return atUtc > new DateTimeOffset(certificate.NotAfter.ToUniversalTime(), TimeSpan.Zero)
            ? CertificateTimeValidity.Expired
            : CertificateTimeValidity.Current;
    }
}
