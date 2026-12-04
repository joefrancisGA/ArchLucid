using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Application.Findings;

/// <summary>Records exact, same-capture pointers, not independent observations or case-ready evidence.</summary>
internal static class AzureStorageCaptureConflictNotes
{
    private const int MaxNotes = 32;
    private const int MaxPayloadLength = 2048;
    private const string ReviewProperty = "evidenceContradiction.review.v1";
    private const string Source = "azure-extractor-package";
    private const string Provenance = "RecordedInSameCapture";
    private const string Limitation = "Both values were recorded in the same pinned Azure inventory capture. This does not establish the effective setting, exposure, or lack of exposure.";
    private const string NextStep = "Compare the cited capture rows and verify the scoped property read-only.";

    internal static RecordedResourceContradictions? Create(Binding binding, Guid runId, Guid contextSnapshotId,
        IReadOnlyDictionary<string, AzureStorageBlobObservationConflicts.CaptureConflict> conflicts)
    {
        if (runId == Guid.Empty || contextSnapshotId == Guid.Empty)
            return null;

        Guid artifactId = binding.Scope.SnapshotId;
        List<Finding> notes = [];

        foreach (var conflict in conflicts.Values.OrderBy(conflict => conflict.First.RowIndex).Take(MaxNotes))
        {
            if (conflict.First.RowIndex is not int first || conflict.Second.RowIndex is not int second)
                continue;

            var evidence = new CaptureEvidence(1, runId, contextSnapshotId, artifactId, binding.EvidenceFingerprint,
                [CreateObservation(artifactId, first, conflict.First.Value),
                    CreateObservation(artifactId, second, conflict.Second.Value)], NextStep);

            notes.Add(new Finding
            {
                FindingId = FormattableString.Invariant($"azure-storage-capture-conflict-{artifactId:N}-{first}"),
                FindingType = AuthorityAnalysisCoverage.ScopedContradictionFindingType,
                PolicyRuleId = AuthorityAnalysisCoverage.ScopedContradictionRuleId,
                Category = "Security",
                EngineType = AzureInventorySecurityBaselineFindingEngine.RegisteredEngineType,
                Severity = FindingSeverity.Info,
                Classification = FindingClassification.ChecklistCoverage,
                EnforcementTier = FindingEnforcementTier.Advisory,
                Title = "Unresolved evidence conflict",
                Rationale = Limitation,
                RecommendedActions = [NextStep],
                Properties = new() { [ReviewProperty] = JsonSerializer.Serialize(evidence, JsonSerializerOptions.Web) }
            });
        }

        return notes.Count == 0 ? null : new(runId, contextSnapshotId, artifactId, notes.AsReadOnly());
    }

    internal static string? FormatForExport(FindingsSnapshot? snapshot)
    {
        if (snapshot?.ResourceCoverage is not { EvidenceArtifactId: var artifactId } || artifactId == Guid.Empty)
            return null;

        List<string> entries = [];

        foreach (Finding note in snapshot.ChecklistCoverage)
        {
            if (entries.Count == MaxNotes)
                break;

            var evidence = Read(snapshot, note, artifactId);
            if (evidence is null)
                continue;

            string rows = string.Join("\n", evidence.Observations.Select(observation =>
                $"- {observation.Value} recorded at {observation.EvidenceReference}"));
            entries.Add($"SHA-256 of UTF-8 decoded resources.json: {evidence.ResourcesSha256}\n\n{rows}");
        }

        return entries.Count == 0 ? null : "## Recorded Azure Storage contradiction evidence\n\n"
            + Limitation + "\n\n" + NextStep + "\n\n" + string.Join("\n\n", entries);
    }

    private static CaptureEvidence? Read(FindingsSnapshot snapshot, Finding? note, Guid artifactId)
    {
        if (note is null || note.FindingType != AuthorityAnalysisCoverage.ScopedContradictionFindingType
            || note.PolicyRuleId != AuthorityAnalysisCoverage.ScopedContradictionRuleId
            || note.EngineType != AzureInventorySecurityBaselineFindingEngine.RegisteredEngineType
            || note.Classification != FindingClassification.ChecklistCoverage
            || note.EnforcementTier != FindingEnforcementTier.Advisory
            || !note.Properties.TryGetValue(ReviewProperty, out string? raw) || raw is not { Length: > 0 and <= MaxPayloadLength })
            return null;

        try
        {
            var evidence = JsonSerializer.Deserialize<CaptureEvidence>(raw, JsonSerializerOptions.Web);
            if (evidence is not { SchemaVersion: 1, Observations: [var first, var second] } || first is null || second is null
                || evidence.RunId == Guid.Empty || evidence.RunId != snapshot.RunId
                || evidence.ContextSnapshotId == Guid.Empty || evidence.ContextSnapshotId != snapshot.ContextSnapshotId
                || evidence.ArtifactId != artifactId
                || evidence.ResourcesSha256 is not { Length: 64 } || !evidence.ResourcesSha256.All(Uri.IsHexDigit)
                || !IsValid(first, artifactId) || !IsValid(second, artifactId)
                || first.RowIndex >= second.RowIndex || first.Value == second.Value)
                return null;

            return evidence;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsValid(CaptureObservation observation, Guid artifactId) =>
        observation.RowIndex >= 0 && observation.Value is "true" or "false" && observation.Source == Source
        && observation.Provenance == Provenance && observation.EvidenceReference == Reference(artifactId, observation.RowIndex);

    private static CaptureObservation CreateObservation(Guid artifactId, int rowIndex, bool value) =>
        new(value ? "true" : "false", Source, Reference(artifactId, rowIndex), Provenance, rowIndex);

    private static string Reference(Guid artifactId, int rowIndex) =>
        FormattableString.Invariant($"package/{artifactId:N}/resources.json/{rowIndex}/properties/allowBlobPublicAccess");

    private sealed record CaptureEvidence(int SchemaVersion, Guid RunId, Guid ContextSnapshotId, Guid ArtifactId,
        string ResourcesSha256, CaptureObservation[] Observations, string NextStep);

    private sealed record CaptureObservation(string Value, string Source, string EvidenceReference, string Provenance,
        int RowIndex);
}
