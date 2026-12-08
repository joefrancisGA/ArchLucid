using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class SecureNowArchitectNeighborhoodExpander
{
    private static readonly HashSet<AzureInventoryChangeType> SeedChangeTypes =
    [
        AzureInventoryChangeType.PermissionChanged,
        AzureInventoryChangeType.NetworkExposureChanged,
        AzureInventoryChangeType.IdentityChanged,
        AzureInventoryChangeType.RelationshipAdded,
        AzureInventoryChangeType.RelationshipRemoved,
        AzureInventoryChangeType.SecurityControlChanged,
    ];

    public static IReadOnlySet<Guid> Expand(
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<AzureInventoryChangeRecord> changes,
        SecureNowAnalysisSnapshot? analysisSnapshot = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(changes);

        IReadOnlyDictionary<string, Guid> cloudResourceIdByArmId =
            (analysisSnapshot ?? new SecureNowAnalysisSnapshot(snapshot)).CloudResourceIdsByArmId;

        HashSet<Guid> seeds = [];

        AiAgentExposureNeighborhoodSeedAugmenter.AppendAllAiWorkloadBindingSeeds(snapshot, seeds, cloudResourceIdByArmId);
        AiAgentExposureNeighborhoodSeedAugmenter.AppendFromInventoryChanges(snapshot, changes, seeds, cloudResourceIdByArmId);

        foreach (AzureInventoryChangeRecord change in changes)
        {

            if (!SeedChangeTypes.Contains(change.ChangeType))
            {
                continue;
            }

            if (change.CloudResourceId is Guid cloudResourceId && cloudResourceId != Guid.Empty)
            {
                seeds.Add(cloudResourceId);
            }

            if (!string.IsNullOrWhiteSpace(change.AzureResourceId)
                && cloudResourceIdByArmId.TryGetValue(change.AzureResourceId, out Guid mappedId))
            {
                seeds.Add(mappedId);
            }
        }

        if (seeds.Count == 0)
        {
            return seeds;
        }

        HashSet<Guid> expanded = new(seeds);
        Dictionary<Guid, HashSet<Guid>> adjacency = BuildAdjacency(snapshot, cloudResourceIdByArmId);

        foreach (Guid seed in seeds)
        {

            if (!adjacency.TryGetValue(seed, out HashSet<Guid>? neighbors))
            {
                continue;
            }

            foreach (Guid neighbor in neighbors)
            {
                expanded.Add(neighbor);
            }
        }

        AiAgentExposureNeighborhoodSeedAugmenter.AppendIdentityBindingsForAiWorkloadsInSeeds(
            snapshot,
            expanded,
            cloudResourceIdByArmId);

        return expanded;
    }

    internal static bool IsPublicIpRemoval(AzureInventoryChangeRecord change) =>
        change.ChangeType == AzureInventoryChangeType.ResourceRemoved
        && string.Equals(change.OldValue, "Microsoft.Network/publicIPAddresses", StringComparison.OrdinalIgnoreCase);

    internal static bool CapturesSupportPublicIpRemoval(
        ScopeContext scope, Guid priorId, AzureInventorySnapshotRecord prior,
        Guid targetId, AzureInventorySnapshotRecord target) =>
        CaptureSupportsRemoval(prior, priorId, scope) && CaptureSupportsRemoval(target, targetId, scope)
        && !string.IsNullOrWhiteSpace(target.SubscriptionId)
        && string.Equals(prior.SubscriptionId, target.SubscriptionId, StringComparison.OrdinalIgnoreCase)
        && prior.CapturedUtc < target.CapturedUtc;

    private static bool CaptureSupportsRemoval(AzureInventorySnapshotRecord capture, Guid snapshotId, ScopeContext scope) =>
        capture.SnapshotId == snapshotId && capture.TenantId == scope.TenantId
        && capture.WorkspaceId == scope.WorkspaceId && capture.ProjectId == scope.ProjectId
        && capture.CaptureStatus == AzureInventoryCaptureStatus.Succeeded
        && capture.CapturedUtc.HasValue && capture.ErrorCount == 0 && capture.WarningCount == 0;

    // A removed address cannot be found in the target index. The prior observed
    // resource and its attachment edges are required to invalidate old dependents.
    internal static bool TrySeedRemovedPublicIps(
        AzureInventorySnapshotDetailReadModel prior,
        AzureInventorySnapshotDetailReadModel target,
        IReadOnlyList<AzureInventoryChangeRecord> removals,
        HashSet<Guid> seeds,
        Dictionary<string, Guid> armIds)
    {
        var priorSnapshot = new SecureNowAnalysisSnapshot(prior);
        var priorResources = priorSnapshot.CloudResourceIdsByArmId;
        var priorAdjacency = BuildAdjacency(prior, priorResources);
        foreach (AzureInventoryChangeRecord change in removals)
        {
            if (change.SnapshotAId != prior.Header.SnapshotId || change.SnapshotBId != target.Header.SnapshotId
                || string.IsNullOrWhiteSpace(change.AzureResourceId)
                || !priorSnapshot.ResourcesByArmId.TryGetValue(change.AzureResourceId, out var removed)
                || !string.Equals(removed.ResourceType, change.OldValue, StringComparison.OrdinalIgnoreCase)
                || !priorResources.TryGetValue(change.AzureResourceId, out Guid removedId)
                || (change.CloudResourceId is Guid expectedId && expectedId != removedId)
                || target.Resources.Any(row => change.AzureResourceId.Equals(row.AzureResourceId, StringComparison.OrdinalIgnoreCase)))
                return false;

            armIds[change.AzureResourceId] = removedId;
            seeds.Add(removedId);
            if (priorAdjacency.TryGetValue(removedId, out HashSet<Guid>? neighbors))
                seeds.UnionWith(neighbors);
        }

        return true;
    }

    private static Dictionary<Guid, HashSet<Guid>> BuildAdjacency(
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyDictionary<string, Guid> cloudResourceIdByArmId)
    {
        Dictionary<Guid, HashSet<Guid>> adjacency = new();

        void AddEdge(Guid left, Guid right)
        {
            if (left == Guid.Empty || right == Guid.Empty || left == right)
            {
                return;
            }

            if (!adjacency.TryGetValue(left, out HashSet<Guid>? leftNeighbors))
            {
                leftNeighbors = [];
                adjacency[left] = leftNeighbors;
            }

            leftNeighbors.Add(right);

            if (!adjacency.TryGetValue(right, out HashSet<Guid>? rightNeighbors))
            {
                rightNeighbors = [];
                adjacency[right] = rightNeighbors;
            }

            rightNeighbors.Add(left);
        }

        foreach (AzureInventoryResourceRelationshipReadModel relationship in snapshot.Relationships)
        {

            if (!cloudResourceIdByArmId.TryGetValue(relationship.FromAzureResourceId, out Guid fromId))
            {
                continue;
            }

            if (!cloudResourceIdByArmId.TryGetValue(relationship.ToAzureResourceId, out Guid toId))
            {
                continue;
            }

            AddEdge(fromId, toId);
        }

        foreach (AzureInventoryResourceRecord resource in snapshot.Resources)
        {

            if (resource.CloudResourceId is not Guid cloudResourceId || cloudResourceId == Guid.Empty)
            {
                continue;
            }

            if (IsNetworkSecurityGroup(resource.ResourceType))
            {
                adjacency.TryAdd(cloudResourceId, []);
            }
        }

        return adjacency;
    }

    private static bool IsNetworkSecurityGroup(string resourceType) =>
        resourceType.Contains("networkSecurityGroups", StringComparison.OrdinalIgnoreCase);
}
