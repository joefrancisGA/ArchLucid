using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>
/// Maps persisted Azure inventory snapshot headers and resource rows into temporal observations
/// and scoped snapshot coherence classification. Does not invent proven validity from capture time alone.
/// </summary>
public static class AzureInventorySnapshotTemporalProducer
{
    public const string ContributorCapExceededReason = "inventory-contributor-cap-exceeded";

    public static ProjectSnapshotScopeKey ResolveScope(AzureInventorySnapshotRecord header)
    {
        ArgumentNullException.ThrowIfNull(header);

        return ProjectSnapshotScopeKey.Create(
            ProjectScopeKey.Create(header.TenantId, header.WorkspaceId, header.ProjectId),
            header.SnapshotId);
    }

    public static bool TryResolveCollectionWindow(
        AzureInventorySnapshotRecord header,
        out ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow window)
    {
        ArgumentNullException.ThrowIfNull(header);
        window = default!;

        if (header.CapturedUtc is not DateTime captured)
            return false;

        DateTime capturedUtc = DateTime.SpecifyKind(captured, DateTimeKind.Utc);
        DateTimeOffset started = new(capturedUtc, TimeSpan.Zero);
        DateTimeOffset ended = started;

        if (header.DurationMs is > 0)
            ended = started.AddMilliseconds(header.DurationMs.Value);
        else if (header.UpdatedUtc != default)
            ended = new DateTimeOffset(DateTime.SpecifyKind(header.UpdatedUtc, DateTimeKind.Utc), TimeSpan.Zero);

        if (started > ended)
            return false;

        window = new ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow(started, ended);

        return true;
    }

    public static IReadOnlyList<TemporalObservation> BuildResourceContributors(
        ProjectSnapshotScopeKey scope,
        ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow window,
        AzureInventorySnapshotRecord header,
        IReadOnlyList<AzureInventoryResourceRecord> resources)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(resources);

        if (resources.Count > TemporalEvidenceLimits.MaximumRequirements)
            return [];

        List<TemporalObservation> contributors = new(resources.Count);

        foreach (AzureInventoryResourceRecord resource in resources)
        {
            if (resource is null)
                continue;

            Guid resourceId = resource.CloudResourceId ?? resource.ResourceRowId;
            TemporalRequirement subject = new(resourceId, AzureInventorySnapshotTemporalAssertionKeys.ResourcePresent);
            string evidenceId = BuildEvidenceId(header, resource);

            contributors.Add(new TemporalObservation(
                scope,
                subject,
                evidenceId,
                window.CollectionStartedUtc,
                window.CollectionEndedUtc,
                window.CollectionStartedUtc,
                window.CollectionEndedUtc,
                EffectiveFromUtc: null,
                EffectiveUntilUtc: null,
                ClockUncertainty: TimeSpan.Zero,
                ResourceVersion: header.CaptureVersion,
                ContinuityVerified: false,
                EventCompletenessClaimed: false));
        }

        return contributors;
    }

    public static ScopedSnapshotCoherenceAssessment ClassifyMaterializedSnapshot(
        AzureInventorySnapshotRecord header,
        IReadOnlyList<AzureInventoryResourceRecord> resources)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(resources);

        ProjectSnapshotScopeKey scope = ResolveScope(header);

        if (!TryResolveCollectionWindow(header, out ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow window))
        {
            return new ScopedSnapshotCoherenceAssessment(
                ScopedSnapshotCoherenceBand.Unknown,
                null,
                null,
                [],
                ScopedSnapshotCoherenceReasons.InvalidCollectionWindow);
        }

        if (resources.Count > TemporalEvidenceLimits.MaximumRequirements)
        {
            return new ScopedSnapshotCoherenceAssessment(
                ScopedSnapshotCoherenceBand.Unknown,
                null,
                null,
                [],
                ContributorCapExceededReason);
        }

        IReadOnlyList<TemporalObservation> contributors =
            BuildResourceContributors(scope, window, header, resources);

        return ScopedSnapshotCoherenceClassifier.Classify(
            scope,
            window,
            sourceConsistencyGuaranteed: false,
            contributors);
    }

    private static string BuildEvidenceId(AzureInventorySnapshotRecord header, AzureInventoryResourceRecord resource)
    {
        if (!string.IsNullOrWhiteSpace(resource.SourceEvidenceReference)
            && TemporalEvidenceIntersection.Token(
                resource.SourceEvidenceReference,
                TemporalEvidenceLimits.MaximumEvidenceReferenceLength))
        {
            return resource.SourceEvidenceReference.Trim();
        }

        return $"azure-inventory:{header.SnapshotId:N}:{resource.ResourceRowId:N}";
    }
}