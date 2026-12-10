namespace ArchLucid.Core.InfraEvidence.PilotIngress;

/// <summary>Stable operator-facing denial codes for automatic pilot closure (FND-201).</summary>
public static class PilotTicketClosureDenialCodes
{
    public const string AnalysisIncomplete = "analysis_incomplete";

    public const string ProofStale = "proof_stale";

    public const string ProofDifferentIngressPath = "proof_different_ingress_path";

    public const string ProofInconclusive = "proof_inconclusive";

    public const string PathStillReachable = "path_still_reachable";

    public const string NewerTopologyKnown = "newer_topology_known";

    public const string VerificationNotPassed = "verification_not_passed";
}