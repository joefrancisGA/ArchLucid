using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Typed read input produced at assessment time, never synthesized from a coverage marker or caller IDs.</summary>
public sealed class PinnedEvidenceContradiction
{
    private PinnedEvidenceContradiction(EvidenceContradictionReporter.EvidencePin pin, Guid resourceId, string product, string subjectKey,
        IReadOnlyList<PinnedContradictionObservation> observations)
    {
        Pin = pin;
        ResourceId = resourceId;
        Product = product;
        SubjectKey = subjectKey;
        Observations = observations;
    }

    internal EvidenceContradictionReporter.EvidencePin Pin { get; }
    internal Guid ResourceId { get; }
    internal string Product { get; }
    internal string SubjectKey { get; }
    internal IReadOnlyList<PinnedContradictionObservation> Observations { get; }

    internal static PinnedEvidenceContradiction? Create(EvidenceContradictionReport? report,
        EvidenceContradictionReporter.EvidencePin pin)
    {
        if (report is null || report.Binding != pin.Binding || report.Interpretations.Count is < 2 or > 32)
            return null;

        var observations = report.Interpretations.Select(row =>
            new PinnedContradictionObservation(row.Value, row.Source, row.Provenance, row.EvidenceReference,
                row.ObservedAt, row.From, row.Until)).ToArray();
        return FromTrustedEvidence(pin, report.ResourceId, report.Product, report.SubjectKey, observations);
    }

    internal static PinnedEvidenceContradiction? FromTrustedEvidence(EvidenceContradictionReporter.EvidencePin pin,
        Guid resourceId, string product, string subjectKey, IReadOnlyList<PinnedContradictionObservation>? observations)
    {
        if (!HasCompletePin(pin) || resourceId == Guid.Empty || product is not ("authority" or "securenow")
            || !IsDigest(subjectKey) || observations is not { Count: >= 2 and <= 32 }
            || observations.Any(row => row is null || !IsDisplayReference(row.Source) || !IsDisplayReference(row.EvidenceReference)
                || !IsNormalizedValue(row.Value) || row.Provenance != ProvenanceKind.ObservedFact
                || row.ObservedAt == default || row.AppliesFrom == default || row.AppliesUntil <= row.AppliesFrom)
            || observations.Select(row => row.Value).Distinct(StringComparer.Ordinal).Take(2).Count() < 2)
            return null;

        // An ambiguous citation cannot stand in for two attributable observations.
        if (observations.GroupBy(row => row.EvidenceReference, StringComparer.Ordinal)
            .Any(group => group.Select(row => row.Value).Distinct(StringComparer.Ordinal).Take(2).Count() > 1))
            return null;

        return new(pin, resourceId, product, subjectKey, Array.AsReadOnly(observations.ToArray()));
    }

    internal static bool HasCompletePin(EvidenceContradictionReporter.EvidencePin pin) =>
        pin.AssessmentId != Guid.Empty && pin.EvidenceArtifactId != Guid.Empty
        && pin.Binding is { Scope.SnapshotId: var snapshotId } && snapshotId != Guid.Empty
        && IsDigest(pin.Binding.EvidenceFingerprint);

    internal static bool IsDigest(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);

    private static bool IsNormalizedValue(string value) => value is "true" or "false" or "secured-by-perimeter"
        || (value is { Length: > 0 and <= 64 } && value.Any(char.IsAsciiDigit)
            && value.All(c => char.IsAsciiDigit(c) || c == '.'));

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
