namespace ArchLucid.Core.Analysis.HistoricalRevalidation;

/// <summary>Human-reviewed campaign materiality. Not inferred from model agreement alone.</summary>
public enum HistoricalCorrectionMateriality
{
    VerifiedMaterial,
    VerifiedNoChange,
    Inconclusive,
}