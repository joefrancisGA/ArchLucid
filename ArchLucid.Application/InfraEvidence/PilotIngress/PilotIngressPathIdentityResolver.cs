using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.PilotIngress;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.PilotIngress;

public static class PilotIngressPathIdentityResolver
{
    public static PilotIngressPathIdentityV1 Resolve(
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        Guid? targetCloudResourceId)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);

        SecurityEvidencePathHopRecord? ingressHop = hops
            .OrderBy(hop => hop.HopOrdinal)
            .FirstOrDefault(hop =>
                hop.FromNodeId.Equals(SecureNowArchitectConstants.InternetPublicExposureNodeId, StringComparison.Ordinal)
                || hop.EdgeType.Equals(SecureNowArchitectConstants.PublicNetworkAccessHopEdgeType, StringComparison.OrdinalIgnoreCase));

        string fingerprint = ingressHop is null
            ? string.Empty
            : $"{ingressHop.EdgeType}|{ingressHop.EvidenceReference}".Trim();

        return new PilotIngressPathIdentityV1
        {
            PathId = path.PathId,
            CanonicalHopHashHex = Convert.ToHexStringLower(path.CanonicalHopHashSha256),
            IngressCloudResourceId = ingressHop?.CloudResourceId,
            TargetCloudResourceId = targetCloudResourceId,
            ProtocolPortFingerprint = fingerprint,
        };
    }

    public static bool MatchesOriginalPath(PilotIngressPathIdentityV1 original, PilotIngressPathIdentityV1 candidate) =>
        original.PathId == candidate.PathId
        && string.Equals(original.CanonicalHopHashHex, candidate.CanonicalHopHashHex, StringComparison.OrdinalIgnoreCase);
}