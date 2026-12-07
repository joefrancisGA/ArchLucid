namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-100 / sec-base-001: Read-only privileged-access MFA posture from authorized exports. No enforcement.</summary>
public static class EntraPrivilegedMfaEvidenceReview
{
    public enum Verdict
    {
        InsufficientEvidence,
        NonCompliant,
        Compliant,
    }

    public static Verdict Evaluate(
        bool directoryRoleAssignmentsCollected,
        bool conditionalAccessPoliciesCollected,
        bool phishingResistantMfaRequiredForPrivilegedRoles)
    {
        if (!directoryRoleAssignmentsCollected || !conditionalAccessPoliciesCollected)
            return Verdict.InsufficientEvidence;

        if (!phishingResistantMfaRequiredForPrivilegedRoles)
            return Verdict.NonCompliant;

        return Verdict.Compliant;
    }
}