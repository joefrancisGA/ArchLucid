namespace ArchLucid.Core.InfraEvidence.PilotIngress;

/// <summary>Trusted analyzer completion, separate from reachability result (FND-200).</summary>
public enum PathAnalysisCompletionStateV1
{
    Unverified = 0,
    TrustedIncomplete = 1,
    TrustedComplete = 2,
}