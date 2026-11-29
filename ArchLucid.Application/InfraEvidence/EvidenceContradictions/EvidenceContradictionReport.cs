using ArchLucid.Contracts.Findings;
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
    public const string ConditionalImpact = "Potential impact is conditional on which observation applies. Exposure is not established.";
    public const string Limitation = "The evidence supports neither a definitive adverse finding nor a finding of no exposure.";
    public const string NextStep = "Ask an authorized reviewer to compare both receipts and verify the scoped property read-only.";
    public const string ReviewBasis = "A reviewer decision is human judgment, not deterministic proof.";

    public string Status => Unresolved;
    public bool CanAssertExposure => false;
    public bool CanAssertAbsence => false;
    public string AlternativesText => string.Join(" / ", Interpretations.Select(item => item.Value)
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
    public string DiagramAnnotation => $"{Unresolved} ({AlternativesText})";
    public string ExportNotice => $"{Unresolved}. Recorded alternatives: {AlternativesText}. "
        + $"{ConditionalImpact} {Limitation} {NextStep} {ReviewBasis}";
}
