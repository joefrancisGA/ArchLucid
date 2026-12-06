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
        FourRealityResourceAccessReader.InventoryEvidence? currentEvidence = null;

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

                AzureInventorySnapshotDetailReadModel evidence = inputs.CurrentEvidenceSnapshot ?? inputs.CurrentSnapshot;
                currentEvidence ??= new(evidence.Resources, evidence.Properties);
                FourRealityAccessPosture observed = currentEvidence.Read(resource);
                FourRealityAccessPosture terraform =
                    FourRealityResourceAccessReader.ReadTerraformIntendedPosture(currentProperties);
                FourRealityAccessPosture diagram =
                    FourRealityResourceAccessReader.ReadDiagramPosture(inputs.DiagramReconciliation, cloudResourceId);
                bool hasPriorCapture = inputs.PriorInventoryPosturesByCloudResourceId.TryGetValue(
                    cloudResourceId, out FourRealityAccessPosture priorObserved);
                if (!hasPriorCapture && inputs.PriorPropertiesByCloudResourceId.TryGetValue(cloudResourceId, out var priorBag))
                    priorObserved = FourRealityResourceAccessReader.ReadObservedPosture(priorBag);

                // A diff hint must not turn an inconclusive prior capture into a private baseline.
                FourRealityAccessPosture historical = hasPriorCapture && priorObserved == FourRealityAccessPosture.Unknown
                    ? FourRealityAccessPosture.Unknown
                    : FourRealityResourceAccessReader.ReadHistoricalPosture(priorObserved, inputs.DiffChanges, cloudResourceId);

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
        const string ResourcePrefix = "resource:";
        const string IdentityPrefix = "identity:";
        ReadOnlySpan<char> candidate = nodeId.AsSpan().Trim();
        bool hasResourcePrefix = candidate.StartsWith(ResourcePrefix, StringComparison.OrdinalIgnoreCase);
        if (hasResourcePrefix)
        {
            candidate = candidate[ResourcePrefix.Length..];
        }
        else if (candidate.StartsWith(IdentityPrefix, StringComparison.OrdinalIgnoreCase))
        {
            candidate = candidate[IdentityPrefix.Length..];
        }

        if (candidate.EndsWith("/"))
        {
            candidate = candidate[..^1];
        }

        if (candidate.IsEmpty)
        {
            return null;
        }

        bool exactArmId = candidate[0] == '/';
        if (!exactArmId && (!hasResourcePrefix || candidate.Contains('/') || candidate.Contains(':')))
        {
            return null;
        }

        ReadOnlySpan<char> matchedArmId = default;
        Guid? matchedCloudId = null;
        foreach (AzureInventoryResourceRecord resource in snapshot.Resources)
        {
            ReadOnlySpan<char> armId = resource.AzureResourceId.AsSpan().Trim();
            if (armId.EndsWith("/"))
            {
                armId = armId[..^1];
            }

            if (armId.IsEmpty || armId[0] != '/')
            {
                continue;
            }

            ReadOnlySpan<char> identity = exactArmId ? armId : armId[(armId.LastIndexOf('/') + 1)..];
            if (!candidate.Equals(identity, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Guid? cloudId = resource.CloudResourceId == Guid.Empty ? null : resource.CloudResourceId;
            if (!matchedArmId.IsEmpty
                && (!matchedArmId.Equals(armId, StringComparison.OrdinalIgnoreCase) || matchedCloudId != cloudId))
            {
                // A short alias can name multiple ARM resources. Never let inventory order choose one.
                return null;
            }

            matchedArmId = armId;
            matchedCloudId = cloudId;
        }

        return matchedCloudId;
    }
}
