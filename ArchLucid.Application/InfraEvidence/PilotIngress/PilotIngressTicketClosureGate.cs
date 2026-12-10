using ArchLucid.Core.InfraEvidence.PilotIngress;

namespace ArchLucid.Application.InfraEvidence.PilotIngress;

public sealed class PilotIngressTicketClosureGate
{
    private readonly Func<PilotIngressPathIdentityV1, PilotIngressPathIdentityV1, bool> _pathIdentityMatches;

    public PilotIngressTicketClosureGate()
        : this(PilotIngressPathIdentityResolver.MatchesOriginalPath)
    {
    }

    internal PilotIngressTicketClosureGate(Func<PilotIngressPathIdentityV1, PilotIngressPathIdentityV1, bool> pathIdentityMatches)
    {
        _pathIdentityMatches = pathIdentityMatches ?? throw new ArgumentNullException(nameof(pathIdentityMatches));
    }

    public PilotTicketClosureDecisionV1 Evaluate(
        Guid findingId,
        Guid instanceId,
        PilotIngressPathIdentityV1 originalIngressPathIdentity,
        PathAnalysisEvidenceRecordV1 evidence,
        bool remediationVerificationPassed,
        DateTime? executionCapturedUtc,
        DateTime? verificationCapturedUtc,
        DateTime decidedUtc)
    {
        ArgumentNullException.ThrowIfNull(originalIngressPathIdentity);
        ArgumentNullException.ThrowIfNull(evidence);

        if (!remediationVerificationPassed)
        {
            return Deny(
                findingId,
                instanceId,
                originalIngressPathIdentity,
                PilotTicketClosureDenialCodes.VerificationNotPassed,
                "Remediation verification did not pass; automatic closure is not allowed.",
                decidedUtc);
        }

        if (!_pathIdentityMatches(originalIngressPathIdentity, evidence.IngressPathIdentity))
        {
            return Deny(
                findingId,
                instanceId,
                originalIngressPathIdentity,
                PilotTicketClosureDenialCodes.ProofDifferentIngressPath,
                "Proof is for a different ingress path.",
                decidedUtc);
        }

        if (!evidence.EvidenceFresh)
        {
            return Deny(
                findingId,
                instanceId,
                originalIngressPathIdentity,
                PilotTicketClosureDenialCodes.ProofStale,
                "Proof is stale.",
                decidedUtc);
        }

        if (evidence.Completion != PathAnalysisCompletionStateV1.TrustedComplete)
        {
            return Deny(
                findingId,
                instanceId,
                originalIngressPathIdentity,
                PilotTicketClosureDenialCodes.AnalysisIncomplete,
                "Analysis incomplete.",
                decidedUtc);
        }

        if (verificationCapturedUtc is DateTime verificationCaptured
            && executionCapturedUtc is DateTime executionCaptured
            && verificationCaptured <= executionCaptured)
        {
            return Deny(
                findingId,
                instanceId,
                originalIngressPathIdentity,
                PilotTicketClosureDenialCodes.NewerTopologyKnown,
                "Verification snapshot is not newer than the execution snapshot.",
                decidedUtc);
        }

        if (evidence.Result == PathAnalysisResultV1.Inconclusive)
        {
            return Deny(
                findingId,
                instanceId,
                originalIngressPathIdentity,
                PilotTicketClosureDenialCodes.ProofInconclusive,
                "Path analysis is inconclusive.",
                decidedUtc);
        }

        if (evidence.Result == PathAnalysisResultV1.Reachable)
        {
            return Deny(
                findingId,
                instanceId,
                originalIngressPathIdentity,
                PilotTicketClosureDenialCodes.PathStillReachable,
                "The original ingress path is still reachable.",
                decidedUtc);
        }

        return new PilotTicketClosureDecisionV1
        {
            FindingId = findingId,
            InstanceId = instanceId,
            OriginalIngressPathIdentity = originalIngressPathIdentity,
            AutomaticClosureAllowed = true,
            AcceptedEvidenceReferences = evidence.EvidenceReferences,
            DecidedUtc = decidedUtc,
        };
    }

    private static PilotTicketClosureDecisionV1 Deny(
        Guid findingId,
        Guid instanceId,
        PilotIngressPathIdentityV1 originalIngressPathIdentity,
        string denialCode,
        string operatorMessage,
        DateTime decidedUtc) =>
        new()
        {
            FindingId = findingId,
            InstanceId = instanceId,
            OriginalIngressPathIdentity = originalIngressPathIdentity,
            AutomaticClosureAllowed = false,
            DenialCode = denialCode,
            OperatorMessage = operatorMessage,
            DecidedUtc = decidedUtc,
        };
}