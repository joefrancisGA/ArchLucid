using System.Security.Cryptography;
using System.Text;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class MaliciousDependencyIdentityBlastRadiusPresenter
{
    internal static string Fingerprint(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim())))[..16];
    }

    internal static MaliciousDependencyIdentityExposureSummary ToSummary(DependencyIdentityExposure exposure)
    {
        ArgumentNullException.ThrowIfNull(exposure);
        (string evidenceClass, IReadOnlyList<string> resources, IReadOnlyList<string> containment) =
            DependencyReachabilityRanker.Rank(exposure);

        return new(
            Fingerprint(exposure.IdentityId),
            exposure.GrantedCapabilities.Count,
            Fingerprint(exposure.BindingEvidenceId),
            evidenceClass,
            resources,
            containment);
    }

    internal static string SummarizeExposure(MaliciousDependencyIdentityExposureSummary summary) =>
        string.Join(';',
            summary.IdentityFingerprint,
            summary.GrantedCapabilityCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            summary.BindingEvidenceFingerprint,
            summary.ReachabilityEvidenceClass,
            string.Join(',', summary.ReachableResourceFingerprints),
            string.Join(',', summary.ContainmentRecommendations));
}
