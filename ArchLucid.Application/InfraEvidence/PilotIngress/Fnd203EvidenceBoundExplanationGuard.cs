using ArchLucid.Core.InfraEvidence.PilotIngress;

namespace ArchLucid.Application.InfraEvidence.PilotIngress;

/// <summary>FND-203: explanations may cite evidence but cannot override deterministic closure.</summary>
public static class Fnd203EvidenceBoundExplanationGuard
{
    public static bool ExplanationWouldOverrideClosure(
        PilotTicketClosureDecisionV1 authoritativeDecision,
        bool explanationClaimsClosureAllowed) =>
        authoritativeDecision.AutomaticClosureAllowed != explanationClaimsClosureAllowed;

    public static bool MaterialClaimIsBoundToEvidence(
        string? citedEvidenceReference,
        PathAnalysisEvidenceRecordV1 evidence) =>
        !string.IsNullOrWhiteSpace(citedEvidenceReference)
        && evidence.EvidenceReferences.Any(reference =>
            string.Equals(reference, citedEvidenceReference, StringComparison.OrdinalIgnoreCase));
}