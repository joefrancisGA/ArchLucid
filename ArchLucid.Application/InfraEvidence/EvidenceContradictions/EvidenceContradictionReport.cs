using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

public enum ConsequenceMateriality { Unknown, Limited, Significant, Critical }
public enum ContradictionPriority { Monitor = 1, Review = 2, UrgentReview = 3 }

public sealed record ContradictionInterpretation(string Value, string Source, ProvenanceKind Provenance,
    string EvidenceReference, IReadOnlyList<string> Lineage, DateTimeOffset ObservedAt,
    DateTimeOffset From, DateTimeOffset Until, string? ConfigurationVersion);

/// <summary>Neutral annotation only. Do not turn this into a graph edge, exposure count, or an authority result.</summary>
public sealed record EvidenceContradictionReport(ResourceAnalysisCoverage.Binding Binding, Guid ResourceId,
    EvidenceAuthority.Claim Claim, string SubjectKey, string Product, ContradictionPriority Priority,
    FindingSeverity PlausibleSeverity, ConsequenceMateriality Materiality, DateTimeOffset AsOf,
    IReadOnlyList<ContradictionInterpretation> Interpretations)
{
    public const string Unresolved = "Unresolved evidence conflict";
    public const string ConditionalImpact = AnalysisCoverageCopy.EvidenceConflictConditionalImpact;
    public const string Limitation = AnalysisCoverageCopy.EvidenceConflictLimitation;
    public const string NextStep = AnalysisCoverageCopy.EvidenceConflictNextStep;
    public const string ReviewBasis = AnalysisCoverageCopy.EvidenceConflictReviewBasis;

    public string Status => Unresolved;
    public bool CanAssertExposure => false;
    public bool CanAssertAbsence => false;
    public string AlternativesText => string.Join(" / ", Interpretations.Select(item => item.Value)
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
    public string DiagramAnnotation => $"{Unresolved} ({AlternativesText})";
    public string ExportNotice => $"{Unresolved}. Recorded alternatives: {AlternativesText}. "
        + $"{ConditionalImpact} {Limitation} {NextStep} {ReviewBasis}";
}
