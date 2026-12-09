using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Tags operational findings that cite AI agent exposure paths (FND-187 / FND-188).</summary>
public static class AiAgentExposureFindingProjector
{
    public static void ApplyToPrivilegePath(
        IDictionary<string, string?> metadata,
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!AiAgentExposurePathMatcher.PrivilegeCandidateOriginatesFromAiWorkload(candidate, snapshot))
        {
            return;
        }

        TagAiAgentExposure(metadata, candidate.Hops, snapshot);

        if (AiRetrievalStoreWriteExposureMatcher.IsRetrievalStoreWritePath(candidate, snapshot))
        {
            metadata[SecureNowArchitectConstants.AiRetrievalStoreWriteExposureMetadataKey] = "true";

            if (AiRetrievalStoreSearchIndexAclEvidence.RequiresInsufficientEvidenceForRetrievalWrite(snapshot, candidate))
            {
                metadata[SecureNowArchitectConstants.AiRetrievalStoreIndexAclInsufficientMetadataKey] = "true";
            }
        }
    }

    public static void ApplyToReachabilityPath(
        IDictionary<string, string?> metadata,
        ReachabilityPathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!AiAgentExposurePathMatcher.ReachabilityCandidateOriginatesFromAiWorkload(candidate, snapshot))
        {
            return;
        }

        TagAiAgentExposure(metadata, candidate.Hops, snapshot);
    }

    public static void ApplyToCapabilityToFlowPath(
        IDictionary<string, string?> metadata,
        CapabilityToFlowCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!AiAgentExposurePathMatcher.CapabilityToFlowCandidateOriginatesFromAiWorkload(candidate, snapshot))
        {
            return;
        }

        TagAiAgentExposure(metadata, candidate.Hops, snapshot);
    }

    public static string AugmentTitleWhenAiExposure(string title, IReadOnlyDictionary<string, string?>? metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (metadata is null)
        {
            return title;
        }

        if (!metadata.TryGetValue(SecureNowArchitectConstants.AiAgentExposureMetadataKey, out string? flag)
            || !string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase))
        {
            return title;
        }

        if (title.StartsWith("AI agent exposure:", StringComparison.OrdinalIgnoreCase))
        {
            return title;
        }

        return $"AI agent exposure: {title}";
    }

    private static void TagAiAgentExposure(
        IDictionary<string, string?> metadata,
        IReadOnlyList<PrivilegePathEdge> hops,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        metadata[SecureNowArchitectConstants.AiAgentExposureMetadataKey] = "true";

        if (AiAgentExposurePathMatcher.TryResolvePrimaryWorkloadAzureResourceId(hops, snapshot, out string workloadArmId))
        {
            metadata[SecureNowArchitectConstants.AiWorkloadAzureResourceIdMetadataKey] = workloadArmId;
        }
    }
}