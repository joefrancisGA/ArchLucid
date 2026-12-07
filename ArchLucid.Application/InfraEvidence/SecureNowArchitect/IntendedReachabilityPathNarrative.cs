using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class IntendedReachabilityPathNarrative
{
    public static string BuildTitle(ReachabilityPathCandidate candidate)
    {
        string start = ShortNodeLabel(candidate.Hops[0].FromNodeId);
        string asset = ShortNodeLabel(candidate.TerminalAssetNodeId);

        return $"Intended reachability: {start} → {asset}";
    }

    public static string BuildDescription(ReachabilityPathCandidate candidate)
    {
        IEnumerable<string> hopDescriptions = candidate.Hops.Select(static hop =>
            $"{ShortNodeLabel(hop.FromNodeId)} -[{hop.EdgeType}]-> {ShortNodeLabel(hop.ToNodeId)}");

        string pathSummary = string.Join("; ", hopDescriptions);

        string confidenceNote = candidate.HasInsufficientEvidenceHop
            ? "Weakest hop: InsufficientEvidence (unverified control or missing input)."
            : "Weakest hop: see path confidence band on the path record.";

        return $"Intended control-plane path — not observed traffic. {confidenceNote} {pathSummary}.";
    }

    internal static string BuildExecutiveSummary(
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        bool hasUnboundHops)
    {
        // An Exposes hop from a recorded Public IP is a configuration fact, including on a Confirmed path.
        // Neither the hop nor the path's confidence band is evidence of a live connection.
        bool recordedPublicIp = hops.Any(static hop => hop.HopOrdinal == 1
            && hop.EdgeType == GraphEdgeTypes.Exposes && IsPublicIpAddressNode(hop.FromNodeId));

        string publicIp = recordedPublicIp ? "Public IP recorded. " : string.Empty;
        string configuration = hasUnboundHops || path.PathConfidenceBand == PathConfidenceBand.InsufficientEvidence
            ? "Stored configuration is incomplete for this intended path."
            : "This path is inferred from stored configuration.";
        return publicIp + "Live reachability was not tested. " + configuration;
    }

    internal static bool IsBoundInventoryHop(SecurityEvidencePathRecord path, SecurityEvidencePathHopRecord hop) =>
        hop.PathId == path.PathId && hop.TenantId == path.TenantId && path.SnapshotId != Guid.Empty
        && string.Equals(hop.EvidenceReference,
            ReachabilityPathMaterializer.EvidenceReference(path.SnapshotId, hop.EdgeType, hop.FromNodeId, hop.ToNodeId),
            StringComparison.Ordinal);

    private static bool IsPublicIpAddressNode(string nodeId)
    {
        const string resourceType = "/providers/Microsoft.Network/publicIPAddresses/";
        int typeIndex = nodeId.LastIndexOf(resourceType, StringComparison.OrdinalIgnoreCase);
        if (typeIndex < 0 || !nodeId.StartsWith("/subscriptions/", StringComparison.OrdinalIgnoreCase))
            return false;

        ReadOnlySpan<char> name = nodeId.AsSpan(typeIndex + resourceType.Length);
        return !name.IsEmpty && !name.Contains('/');
    }

    private static string ShortNodeLabel(string nodeId)
    {
        if (nodeId.Equals(SecureNowArchitectConstants.InternetPublicExposureNodeId, StringComparison.Ordinal))
        {
            return "internet";
        }

        int lastSlash = nodeId.LastIndexOf('/');

        return lastSlash >= 0 ? nodeId[(lastSlash + 1)..] : nodeId;
    }
}
