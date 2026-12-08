using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>AI workload capability-to-flow paths that surface egress risk (FND-189).</summary>
public static class AiEgressCapabilityToFlowMatcher
{
    public static bool ShouldTagOperationalFinding(
        CapabilityToFlowCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!AiAgentExposurePathMatcher.CapabilityToFlowCandidateOriginatesFromAiWorkload(candidate, snapshot))
        {
            return false;
        }

        if (candidate.HasUnrestrictedEgressHop)
        {
            return true;
        }

        if (AiEgressDestinationClassifier.IsEgressDestination(candidate.TerminalResourceType))
        {
            return true;
        }

        return false;
    }
}