using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Lists AI workload resources on a snapshot (FND-185).</summary>
public static class AzureAiWorkloadCatalog
{
    public static IReadOnlyList<AzureAiWorkloadRecord> List(AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        List<AzureAiWorkloadRecord> results = [];

        foreach (AzureInventoryResourceRecord resource in snapshot.Resources)
        {
            if (!AzureAiWorkloadClassifier.TryClassify(resource.ResourceType, out AzureAiWorkloadKind kind))
            {
                continue;
            }

            results.Add(new AzureAiWorkloadRecord
            {
                Resource = resource,
                Kind = kind,
            });
        }

        return results
            .OrderBy(record => record.Resource.AzureResourceId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}