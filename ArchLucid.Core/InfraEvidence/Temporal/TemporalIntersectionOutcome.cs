namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Whether required assertions share a supported common effective interval.</summary>
public enum TemporalIntersectionOutcome
{
    Unknown = 0,
    Incompatible = 1,
    Coherent = 2,
}