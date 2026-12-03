using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Typed read input produced at assessment time, never synthesized from a coverage marker or caller IDs.</summary>
public sealed class PinnedEvidenceContradiction
{
    private PinnedEvidenceContradiction(EvidenceContradictionReport report, EvidenceContradictionReporter.EvidencePin pin,
        IReadOnlyList<PinnedContradictionObservation> observations)
    {
        Report = report;
        Pin = pin;
        Observations = observations;
    }

    internal EvidenceContradictionReport Report { get; }
    internal EvidenceContradictionReporter.EvidencePin Pin { get; }
    internal IReadOnlyList<PinnedContradictionObservation> Observations { get; }

    internal static PinnedEvidenceContradiction? Create(EvidenceContradictionReport? report,
        EvidenceContradictionReporter.EvidencePin pin)
    {
        if (report is null || report.Binding != pin.Binding || pin.AssessmentId == Guid.Empty
            || pin.EvidenceArtifactId == Guid.Empty || report.Interpretations.Count is < 2 or > 32
            || report.Interpretations.Any(row => !IsDisplayReference(row.Source) || !IsDisplayReference(row.EvidenceReference))
            || report.Interpretations.Select(row => row.Value).Distinct(StringComparer.Ordinal).Take(2).Count() < 2)
            return null;

        // An ambiguous citation cannot stand in for two attributable observations.
        if (report.Interpretations.GroupBy(row => row.EvidenceReference, StringComparer.Ordinal)
            .Any(group => group.Select(row => row.Value).Distinct(StringComparer.Ordinal).Take(2).Count() > 1))
            return null;

        var observations = report.Interpretations.Select(row =>
            new PinnedContradictionObservation(row.Value, row.Source, row.Provenance, row.EvidenceReference,
                row.ObservedAt, row.From, row.Until)).ToArray();
        return new(report, pin, Array.AsReadOnly(observations));
    }

    private static bool IsDisplayReference(string value) => value is { Length: > 0 and <= 256 }
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or ':' or '/')
        && !value.Contains("://", StringComparison.Ordinal) && !value.StartsWith("//", StringComparison.Ordinal);
}

/// <summary>One normalized cited observation. Raw payloads, storage addresses and lineage are not included.</summary>
public sealed record PinnedContradictionObservation(
    string Value, string Source, ProvenanceKind Provenance, string EvidenceReference,
    DateTimeOffset ObservedAt, DateTimeOffset AppliesFrom, DateTimeOffset AppliesUntil);

/// <summary>The advisory evidence at the exact authorized assessment pin, plus an optional open case ID.</summary>
public sealed record PinnedEvidenceContradictionReview(
    Guid AssessmentId, Guid EvidenceArtifactId, Guid ResourceId, string Status,
    IReadOnlyList<PinnedContradictionObservation> Observations, Guid? ReviewCaseId);
