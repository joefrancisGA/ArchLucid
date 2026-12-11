using ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

namespace ArchLucid.Application.InfraEvidence.NsgChangeRemediation;

public sealed class NsgSessionContainmentFindingClosureGate
{
    public NsgSessionContainmentClosureDecisionV1 Evaluate(
        Guid findingId,
        Guid instanceId,
        NsgChangeRemediationVerificationVerdictV1 verdict,
        bool remediationVerificationPassed,
        DateTime decidedUtc)
    {
        ArgumentNullException.ThrowIfNull(verdict);

        if (!remediationVerificationPassed)
        {
            return Deny(
                findingId,
                instanceId,
                NsgSessionContainmentClosureDenialCodes.RemediationVerificationNotPassed,
                "Remediation verification did not pass; session-containment closure is not allowed.",
                decidedUtc);
        }

        if (verdict.SessionContainment == NsgRemediationVerificationClaimStatus.Verified)
        {
            return new NsgSessionContainmentClosureDecisionV1
            {
                FindingId = findingId,
                InstanceId = instanceId,
                AutomaticClosureAllowed = true,
                AcceptedEvidenceReferences = verdict.EvidenceReferences,
                DecidedUtc = decidedUtc,
            };
        }

        if (verdict.SessionContainment == NsgRemediationVerificationClaimStatus.NotVerified)
        {
            return Deny(
                findingId,
                instanceId,
                NsgSessionContainmentClosureDenialCodes.SessionStillActive,
                "An in-scope session may still be active after the NSG change; containment finding stays open.",
                decidedUtc);
        }

        if (verdict.MissingEvidenceFollowUps.Count > 0)
        {
            return Deny(
                findingId,
                instanceId,
                NsgSessionContainmentClosureDenialCodes.InsufficientSessionTelemetry,
                verdict.MissingEvidenceFollowUps[0],
                decidedUtc);
        }

        return Deny(
            findingId,
            instanceId,
            NsgSessionContainmentClosureDenialCodes.SessionContainmentUnknown,
            "Session containment is unknown; do not close the containment finding.",
            decidedUtc);
    }

    private static NsgSessionContainmentClosureDecisionV1 Deny(
        Guid findingId,
        Guid instanceId,
        string denialCode,
        string operatorMessage,
        DateTime decidedUtc) =>
        new()
        {
            FindingId = findingId,
            InstanceId = instanceId,
            AutomaticClosureAllowed = false,
            DenialCode = denialCode,
            OperatorMessage = operatorMessage,
            DecidedUtc = decidedUtc,
        };
}