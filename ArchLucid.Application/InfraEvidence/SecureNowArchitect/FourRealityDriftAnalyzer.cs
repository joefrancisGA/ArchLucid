using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public static class FourRealityDriftAnalyzer
{
    private static readonly HashSet<PathKind> DriftSourcePathKinds =
    [
        PathKind.Privilege,
        PathKind.IntendedReachability,
    ];

    public static IReadOnlyList<FourRealityDriftCandidate> Analyze(FourRealityDriftAnalysisInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        List<FourRealityDriftCandidate> candidates = [];
        HashSet<string> dedupeKeys = new(StringComparer.Ordinal);

        foreach (SecurityEvidencePathRecord sourcePath in inputs.SourcePaths)
        {

            if (!DriftSourcePathKinds.Contains(sourcePath.PathKind))
            {
                continue;
            }

            if (!inputs.HopsByPathId.TryGetValue(sourcePath.PathId, out IReadOnlyList<SecurityEvidencePathHopRecord>? hops)
                || hops.Count == 0)
            {
                continue;
            }

            foreach (Guid cloudResourceId in CollectCloudResourceIds(inputs.CurrentSnapshot, hops))
            {
                AzureInventoryResourceRecord? resource = inputs.CurrentSnapshot.Resources
                    .FirstOrDefault(item => item.CloudResourceId == cloudResourceId);

                if (resource is null)
                {
                    continue;
                }

                IReadOnlyDictionary<string, string> currentProperties =
                    FourRealityResourceAccessReader.BuildPropertyBag(inputs.CurrentSnapshot, cloudResourceId);

                IReadOnlyDictionary<string, string>? priorProperties =
                    inputs.PriorPropertiesByCloudResourceId.TryGetValue(cloudResourceId, out IReadOnlyDictionary<string, string>? bag)
                        ? bag
                        : null;

                FourRealityAccessPosture observed =
                    FourRealityResourceAccessReader.ReadObservedPosture(currentProperties);
                FourRealityAccessPosture terraform =
                    FourRealityResourceAccessReader.ReadTerraformIntendedPosture(currentProperties);
                FourRealityAccessPosture diagram =
                    FourRealityResourceAccessReader.ReadDiagramPosture(inputs.DiagramReconciliation, cloudResourceId);
                FourRealityAccessPosture historical =
                    FourRealityResourceAccessReader.ReadHistoricalPosture(
                        priorProperties,
                        inputs.DiffChanges,
                        cloudResourceId);

                bool isDrift = FourRealityResourceAccessReader.IsDrift(observed, terraform, diagram, historical);
                inputs.ResourceCoverage?.Record(resource, observed,
                    terraform, diagram, historical, isDrift);

                if (!isDrift)
                {
                    continue;
                }

                AzureInventoryChangeRecord? relatedChange = inputs.DiffChanges
                    .Where(change => change.CloudResourceId == cloudResourceId)
                    .FirstOrDefault(change =>
                        change.ChangeType is AzureInventoryChangeType.NetworkExposureChanged
                            or AzureInventoryChangeType.PermissionChanged);

                string dedupeKey =
                    $"{sourcePath.PathId:D}:{cloudResourceId:D}:{relatedChange?.ChangeId.ToString("D") ?? "none"}";

                if (!dedupeKeys.Add(dedupeKey))
                {
                    continue;
                }

                candidates.Add(new FourRealityDriftCandidate
                {
                    SourcePathId = sourcePath.PathId,
                    SourcePathKind = sourcePath.PathKind,
                    CloudResourceId = cloudResourceId,
                    AzureResourceId = resource.AzureResourceId,
                    ResourceType = resource.ResourceType,
                    RelatedChangeId = relatedChange?.ChangeId,
                    InventoryDiffId = inputs.InventoryDiffId,
                    ObservedPosture = observed,
                    TerraformPosture = terraform,
                    DiagramPosture = diagram,
                    HistoricalPosture = historical,
                    SourceHops = hops,
                });
            }
        }

        return candidates;
    }

    public static HashSet<Guid> CollectCloudResourceIdsForSourcePaths(
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<SecurityEvidencePathRecord> sourcePaths,
        IReadOnlyDictionary<Guid, IReadOnlyList<SecurityEvidencePathHopRecord>> hopsByPathId)
    {
        HashSet<Guid> cloudResourceIds = [];

        foreach (SecurityEvidencePathRecord sourcePath in sourcePaths)
        {
            if (!hopsByPathId.TryGetValue(sourcePath.PathId, out IReadOnlyList<SecurityEvidencePathHopRecord>? hops)
                || hops.Count == 0)
            {
                continue;
            }

            foreach (Guid cloudResourceId in CollectCloudResourceIds(snapshot, hops))
            {
                cloudResourceIds.Add(cloudResourceId);
            }
        }

        return cloudResourceIds;
    }

    private static IEnumerable<Guid> CollectCloudResourceIds(
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops)
    {
        HashSet<Guid> cloudResourceIds = [];

        foreach (SecurityEvidencePathHopRecord hop in hops)
        {

            if (hop.CloudResourceId is Guid hopCloudResourceId && hopCloudResourceId != Guid.Empty)
            {
                cloudResourceIds.Add(hopCloudResourceId);
            }

            Guid? fromResourceId = ResolveCloudResourceId(snapshot, hop.FromNodeId);

            if (fromResourceId is Guid fromId)
            {
                cloudResourceIds.Add(fromId);
            }

            Guid? toResourceId = ResolveCloudResourceId(snapshot, hop.ToNodeId);

            if (toResourceId is Guid toId)
            {
                cloudResourceIds.Add(toId);
            }
        }

        return cloudResourceIds;
    }

    private static Guid? ResolveCloudResourceId(AzureInventorySnapshotDetailReadModel snapshot, string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return null;
        }

        AzureInventoryResourceRecord? directMatch = snapshot.Resources
            .FirstOrDefault(resource =>
                string.Equals(resource.AzureResourceId, nodeId, StringComparison.OrdinalIgnoreCase)
                || nodeId.EndsWith(resource.AzureResourceId, StringComparison.OrdinalIgnoreCase));

        if (directMatch?.CloudResourceId is Guid cloudResourceId && cloudResourceId != Guid.Empty)
        {
            return cloudResourceId;
        }

        if (nodeId.StartsWith("resource:", StringComparison.OrdinalIgnoreCase))
        {
            string suffix = nodeId["resource:".Length..];

            string resourceNameSuffix = "/" + suffix;
            directMatch = snapshot.Resources.FirstOrDefault(resource =>
                    string.Equals(resource.AzureResourceId, suffix, StringComparison.OrdinalIgnoreCase)
                    || resource.AzureResourceId.EndsWith(resourceNameSuffix, StringComparison.OrdinalIgnoreCase))
                ?? snapshot.Resources.FirstOrDefault(resource =>
                    resource.AzureResourceId.Contains(suffix, StringComparison.OrdinalIgnoreCase));

            if (directMatch?.CloudResourceId is Guid resourceId && resourceId != Guid.Empty)
            {
                return resourceId;
            }
        }

        return null;
    }
}
