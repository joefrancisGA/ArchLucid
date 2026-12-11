namespace ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

/// <summary>Per-axis verification state for an Azure NSG rule change (stateful NSG semantics).</summary>
public enum NsgRemediationVerificationClaimStatus
{
    Unknown = 0,
    Verified = 1,
    NotVerified = 2,
}