using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>FND-189 copy: may-reach egress from AI-bound identities — not observed flow.</summary>
public static class AiEgressCapabilityToFlowNarrative
{
    public static string AugmentTitle(string title, IReadOnlyDictionary<string, string?>? metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (!HasEgressExposure(metadata))
        {
            return title;
        }

        if (title.StartsWith("AI egress exposure:", StringComparison.OrdinalIgnoreCase))
        {
            return title;
        }

        return $"AI egress exposure: {title}";
    }

    public static string AugmentDescription(
        string description,
        IReadOnlyDictionary<string, string?>? metadata,
        CapabilityToFlowCandidate candidate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        if (!HasEgressExposure(metadata))
        {
            return description;
        }

        string identity = candidate.WorkloadIdentityNodeId;
        string destination = AiEgressDestinationClassifier.ResolveDestinationLabel(
            candidate.TerminalResourceType,
            candidate.DataAssetNodeId);

        string reachSentence =
            $"Bound identity {identity} may reach {destination} from cited permissions and snapshot dependencies. This is capability-to-flow, not observed traffic or flow-log proof.";

        if (candidate.HasUnrestrictedEgressHop)
        {
            return $"{reachSentence} Workload subnet may reach outbound destinations per cited NSG allow rules. {description}";
        }

        return $"{reachSentence} {description}";
    }

    private static bool HasEgressExposure(IReadOnlyDictionary<string, string?>? metadata)
    {
        if (metadata is null)
        {
            return false;
        }

        return metadata.TryGetValue(SecureNowArchitectConstants.AiEgressExposureMetadataKey, out string? flag)
            && string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
    }
}