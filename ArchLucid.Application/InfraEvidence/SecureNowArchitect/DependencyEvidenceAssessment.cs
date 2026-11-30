namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

// Supplied by an authorized verifier, not by arbitrary advisory JSON.
// Completeness is scoped to an ecosystem and a dated catalog snapshot.
internal sealed record VerifiedDependencyCatalog(
    string EvidenceId, DateTimeOffset VerifiedAt, DateTimeOffset ValidUntil,
    IReadOnlyList<VerifiedMaliciousVersion> Entries,
    IReadOnlyList<string> CompleteEcosystems);

internal sealed record DependencyAssessmentResult(
    bool InventoryParsedCompletely, bool CatalogCurrent,
    IReadOnlyList<(DependencyObservation Observation, DependencyMatch Match)> Findings);

internal sealed record AuthorizedDependencyAssessmentResult(
    bool AllInventoriesParsedCompletely, bool CatalogCurrent,
    IReadOnlyList<MaliciousDependencyActionableFinding> ActionableFindings,
    IReadOnlyList<(DependencyObservation Observation, DependencyMatch Match)> Findings);

internal static class DependencyEvidenceAssessment
{
    public static DependencyAssessmentResult AssessCycloneDx(
        string json, string artifactId, DateTimeOffset observedAt,
        VerifiedDependencyCatalog catalog, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var inventory = CycloneDxDependencyEvidenceReader.Read(json, artifactId, observedAt);
        return AssessInventory(inventory, catalog, now);
    }

    public static AuthorizedDependencyAssessmentResult AssessAuthorizedArtifacts(
        IReadOnlyList<DependencyEvidenceArtifact> artifacts,
        VerifiedDependencyCatalog catalog, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(artifacts);
        ArgumentNullException.ThrowIfNull(catalog);
        var inventories = new List<DependencyInventoryRead>();
        foreach (DependencyEvidenceArtifact artifact in artifacts)
        {
            if (artifact is null || string.IsNullOrWhiteSpace(artifact.EvidenceId))
                continue;

            inventories.Add(artifact.Kind switch
            {
                DependencyEvidenceArtifactKind.CycloneDxSbom =>
                    CycloneDxDependencyEvidenceReader.Read(artifact.Json, artifact.EvidenceId, artifact.ObservedAt),
                DependencyEvidenceArtifactKind.NpmPackageLock =>
                    NpmPackageLockDependencyEvidenceReader.Read(artifact.Json, artifact.EvidenceId, artifact.ObservedAt),
                DependencyEvidenceArtifactKind.ContainerWorkloadManifest =>
                    ContainerWorkloadImageDependencyEvidenceReader.Read(artifact.Json, artifact.EvidenceId, artifact.ObservedAt),
                DependencyEvidenceArtifactKind.NuGetPackagesLock =>
                    NuGetPackagesLockDependencyEvidenceReader.Read(artifact.Json, artifact.EvidenceId, artifact.ObservedAt),
                DependencyEvidenceArtifactKind.OciImageIndex =>
                    OciImageIndexDependencyEvidenceReader.Read(artifact.Json, artifact.EvidenceId, artifact.ObservedAt),
                _ => new DependencyInventoryRead([], false),
            });
        }

        var assessment = AssessInventories(inventories, catalog, now);
        var actionable = ToActionableFindings(assessment.Findings);
        return new(assessment.InventoryParsedCompletely, assessment.CatalogCurrent, actionable, assessment.Findings);
    }

    private static DependencyAssessmentResult AssessInventory(
        DependencyInventoryRead inventory, VerifiedDependencyCatalog catalog, DateTimeOffset now)
        => AssessInventories([inventory], catalog, now);

    private static DependencyAssessmentResult AssessInventories(
        IReadOnlyList<DependencyInventoryRead> inventories, VerifiedDependencyCatalog catalog, DateTimeOffset now)
    {
        var current = CatalogCurrent(catalog, now);
        IReadOnlyList<VerifiedMaliciousVersion> entries = current
            ? catalog.Entries.Where(a => a.VerifiedAt <= catalog.VerifiedAt).ToArray()
            : [];
        var findings = new List<(DependencyObservation Observation, DependencyMatch Match)>();
        bool complete = inventories.Count > 0;
        foreach (DependencyInventoryRead inventory in inventories)
        {
            complete = complete && inventory.Complete;
            foreach (DependencyObservation observation in inventory.Observations)
            {
                bool ecosystemComplete = current && catalog.CompleteEcosystems.Contains(observation.Ecosystem)
                    && entries.Count == catalog.Entries.Count;
                findings.Add((observation, MaliciousDependencyMatcher.Assess(
                    observation, entries, now, ecosystemComplete)));
            }
        }

        return new(complete, current, DeduplicateFindings(findings));
    }

    private static IReadOnlyList<(DependencyObservation Observation, DependencyMatch Match)> DeduplicateFindings(
        IReadOnlyList<(DependencyObservation Observation, DependencyMatch Match)> findings)
    {
        var groups = findings.GroupBy(
            row => (row.Observation.Ecosystem, row.Observation.Package, row.Observation.Version,
                row.Observation.Kind, row.Match.State, row.Observation.EvidenceId),
            row => row,
            EqualityComparer<(string, string, string?, DependencyEvidenceKind, DependencyMatchState, string)>.Default);
        var merged = new List<(DependencyObservation Observation, DependencyMatch Match)>();
        foreach (var group in groups)
        {
            var representative = group.First();
            string[] advisoryIds = group.SelectMany(g => g.Match.AdvisoryIds)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();
            merged.Add((representative.Observation,
                representative.Match with { AdvisoryIds = advisoryIds }));
        }

        return merged;
    }

    private static IReadOnlyList<MaliciousDependencyActionableFinding> ToActionableFindings(
        IReadOnlyList<(DependencyObservation Observation, DependencyMatch Match)> findings)
        => findings.Where(row => row.Match.State == DependencyMatchState.Affected)
            .Select(row => new MaliciousDependencyActionableFinding(
                row.Observation.Ecosystem,
                row.Observation.Package,
                row.Observation.Version,
                row.Observation.Kind,
                row.Match.State,
                row.Match.AdvisoryIds,
                row.Observation.EvidenceId,
                row.Observation.ObservedAt))
            .ToArray();

    private static bool CatalogCurrent(VerifiedDependencyCatalog catalog, DateTimeOffset now) =>
        !string.IsNullOrWhiteSpace(catalog.EvidenceId) &&
        catalog.VerifiedAt <= now && catalog.ValidUntil >= now &&
        catalog.ValidUntil >= catalog.VerifiedAt;
}
