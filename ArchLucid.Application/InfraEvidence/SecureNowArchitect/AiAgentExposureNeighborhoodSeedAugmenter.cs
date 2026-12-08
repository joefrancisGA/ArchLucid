using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Adds AI workload and bound identity seeds for neighborhood recompute (FND-187).</summary>
internal static class AiAgentExposureNeighborhoodSeedAugmenter
{
    /// <summary>Seeds every classified AI workload and its bound identity for neighborhood runs (FND-187).</summary>
    public static void AppendAllAiWorkloadBindingSeeds(
        AzureInventorySnapshotDetailReadModel snapshot,
        ISet<Guid> seeds,
        IReadOnlyDictionary<string, Guid> cloudResourceIdByArmId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentNullException.ThrowIfNull(cloudResourceIdByArmId);

        foreach (AzureAiWorkloadRecord workload in AzureAiWorkloadCatalog.List(snapshot))
        {
            AppendWorkloadAndIdentitySeeds(workload.Resource, snapshot, seeds, cloudResourceIdByArmId);
        }
    }

    public static void AppendFromInventoryChanges(
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<AzureInventoryChangeRecord> changes,
        ISet<Guid> seeds,
        IReadOnlyDictionary<string, Guid> cloudResourceIdByArmId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentNullException.ThrowIfNull(cloudResourceIdByArmId);

        foreach (AzureInventoryChangeRecord change in changes)
        {
            if (string.IsNullOrWhiteSpace(change.AzureResourceId))
            {
                continue;
            }

            AzureInventoryResourceRecord? resource = snapshot.Resources
                .FirstOrDefault(row => row.AzureResourceId.Equals(change.AzureResourceId, StringComparison.OrdinalIgnoreCase));

            if (resource is null || !AzureAiWorkloadClassifier.IsAiWorkloadResourceType(resource.ResourceType))
            {
                continue;
            }

            AppendWorkloadAndIdentitySeeds(resource, snapshot, seeds, cloudResourceIdByArmId);
        }
    }

    public static void AppendIdentityBindingsForAiWorkloadsInSeeds(
        AzureInventorySnapshotDetailReadModel snapshot,
        ISet<Guid> seeds,
        IReadOnlyDictionary<string, Guid> cloudResourceIdByArmId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentNullException.ThrowIfNull(cloudResourceIdByArmId);

        if (seeds.Count == 0)
        {
            return;
        }

        Dictionary<Guid, AzureAiWorkloadRecord> workloadByCloudId = AzureAiWorkloadCatalog.List(snapshot)
            .Where(record => record.Resource.CloudResourceId is Guid id && id != Guid.Empty)
            .ToDictionary(record => record.Resource.CloudResourceId!.Value, record => record);

        foreach (Guid seed in seeds.ToArray())
        {
            if (!workloadByCloudId.TryGetValue(seed, out AzureAiWorkloadRecord? workload))
            {
                continue;
            }

            AppendIdentitySeed(workload, snapshot, seeds, cloudResourceIdByArmId);
        }
    }

    private static void AppendWorkloadAndIdentitySeeds(
        AzureInventoryResourceRecord workloadResource,
        AzureInventorySnapshotDetailReadModel snapshot,
        ISet<Guid> seeds,
        IReadOnlyDictionary<string, Guid> cloudResourceIdByArmId)
    {
        if (workloadResource.CloudResourceId is Guid workloadCloudId && workloadCloudId != Guid.Empty)
        {
            seeds.Add(workloadCloudId);
        }

        if (!AzureAiWorkloadClassifier.TryClassify(workloadResource.ResourceType, out AzureAiWorkloadKind kind))
        {
            return;
        }

        AzureAiWorkloadRecord workload = new()
        {
            Resource = workloadResource,
            Kind = kind,
        };

        AppendIdentitySeed(workload, snapshot, seeds, cloudResourceIdByArmId);
    }

    private static void AppendIdentitySeed(
        AzureAiWorkloadRecord workload,
        AzureInventorySnapshotDetailReadModel snapshot,
        ISet<Guid> seeds,
        IReadOnlyDictionary<string, Guid> cloudResourceIdByArmId)
    {
        AzureAiWorkloadIdentityBinding binding = AzureAiWorkloadIdentityBinder.BindOne(workload, snapshot);

        if (!binding.HasIdentityBinding || string.IsNullOrWhiteSpace(binding.IdentityNodeId))
        {
            return;
        }

        if (cloudResourceIdByArmId.TryGetValue(binding.IdentityNodeId, out Guid identityCloudId) && identityCloudId != Guid.Empty)
        {
            seeds.Add(identityCloudId);
        }
    }
}