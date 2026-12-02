using ArchLucid.Persistence.Serialization;

namespace ArchLucid.Persistence.Findings;

/// <summary>Merges snapshot header fields stored only in <c>FindingsJson</c> onto relational read models.</summary>
internal static class FindingsSnapshotMetadataMerger
{
    internal static void MergeFromFindingsJson(FindingsSnapshot snapshot, string? findingsJson)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (string.IsNullOrWhiteSpace(findingsJson))
            return;

        FindingsSnapshot? header = JsonEntitySerializer.Deserialize<FindingsSnapshot>(findingsJson);

        // JSON `"engineFailures": null` / `"checklistCoverage": null` must not wipe list defaults —
        // buyer-summary coverage projection and commit classifier throw on null EngineFailures.
        snapshot.EngineFailures = header.EngineFailures ?? [];
        snapshot.RequirementComparisonRecovery = header.RequirementComparisonRecovery;
        snapshot.EvaluationConfidenceEnrichmentSkipped = header.EvaluationConfidenceEnrichmentSkipped;
        snapshot.GenerationStatus = header.GenerationStatus;
        snapshot.ChecklistCoverage = header.ChecklistCoverage ?? [];
        FindingPayloadJsonCodec.HydrateJsonElementPayloads(snapshot.ChecklistCoverage);
        snapshot.InsightDensityCuration = header.InsightDensityCuration;
        snapshot.ResourceAnalysisCoverageIncomplete = header.ResourceAnalysisCoverageIncomplete;
        snapshot.ResourceCoverage = header.ResourceCoverage;
        snapshot.WithheldFindings = header.WithheldFindings ?? [];
        snapshot.TotalEstimatedSavings = header.TotalEstimatedSavings;
        RestoreFindingEnvelopeMetadata(snapshot.Findings, header.Findings);
    }

    private static void RestoreFindingEnvelopeMetadata(List<Finding> findings, List<Finding> storedEnvelope)
    {
        // Matching ordinals are also required to keep the JSON copy from substituting a
        // different relational finding. All relational content remains authoritative.
        for (int i = 0; i < findings.Count && i < storedEnvelope.Count; i++)
        {
            Finding current = findings[i];
            Finding stored = storedEnvelope[i];
            if (!string.Equals(current.FindingId, stored.FindingId, StringComparison.Ordinal))
                continue;

            // No relational column stores this value.
            current.ProjectedImpactUsd = stored.ProjectedImpactUsd;

            // The original inventory hashes serialized the original dictionary order. SQL
            // records properties in ordinal key order. Restore the original order without
            // replacing any value, masking a removal, or losing a newly added property.
            Dictionary<string, string> ordered = new(StringComparer.Ordinal);
            foreach (string key in stored.Properties.Keys)
            {
                if (current.Properties.TryGetValue(key, out string? value))
                    ordered.Add(key, value);
            }

            foreach ((string key, string value) in current.Properties)
                ordered.TryAdd(key, value);

            current.Properties = ordered;
        }
    }
}
