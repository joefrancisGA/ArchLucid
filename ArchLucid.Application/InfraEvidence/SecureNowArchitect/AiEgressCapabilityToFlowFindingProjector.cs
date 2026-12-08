using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Tags capability-to-flow findings for AI egress exposure (FND-189).</summary>
public static class AiEgressCapabilityToFlowFindingProjector
{
    public static void ApplyToCapabilityToFlowPath(
        IDictionary<string, string?> metadata,
        CapabilityToFlowCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!AiEgressCapabilityToFlowMatcher.ShouldTagOperationalFinding(candidate, snapshot))
        {
            return;
        }

        metadata[SecureNowArchitectConstants.AiEgressExposureMetadataKey] = "true";
    }
}