namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Deterministic reasons to extend SecureNow / architecture analysis depth (TB-2411).</summary>
public enum AdaptiveAnalysisExtensionReason
{
    InternetExposure = 0,
    PrivilegedIdentity = 1,
    RegulatedOrCrownJewelData = 2,
    CrossRegionWriteDependency = 3,
    CascadingDependency = 4,
    Contradiction = 5,
    LowEvidenceCompleteness = 6,
    BudgetExhausted = 7,
}