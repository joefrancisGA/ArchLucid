using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Active human assertions that declare untrusted influence on AI workloads (FND-190).</summary>
public static class AiDeclaredInfluenceCatalog
{
    public static IReadOnlyList<AiDeclaredInfluenceBinding> ListActive(
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<SecurityAssetAssertionRecord> assertions,
        DateTime asOfUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(assertions);

        Dictionary<Guid, AzureAiWorkloadRecord> workloadByCloudId = AzureAiWorkloadCatalog.List(snapshot)
            .Where(record => record.Resource.CloudResourceId is Guid id && id != Guid.Empty)
            .ToDictionary(record => record.Resource.CloudResourceId!.Value, record => record);

        List<AiDeclaredInfluenceBinding> results = [];

        foreach (SecurityAssetAssertionRecord assertion in assertions)
        {
            if (assertion.Status != SecurityAssetAssertionStatus.Active)
            {
                continue;
            }

            if (assertion.ExpirationUtc <= asOfUtc)
            {
                continue;
            }

            if (!AiDeclaredInfluenceEvidenceReference.TryParse(assertion.EvidenceReference, out string sourceLabel))
            {
                continue;
            }

            if (!workloadByCloudId.TryGetValue(assertion.CloudResourceId, out AzureAiWorkloadRecord? workload))
            {
                continue;
            }

            results.Add(new AiDeclaredInfluenceBinding
            {
                AssertionId = assertion.AssertionId,
                WorkloadCloudResourceId = assertion.CloudResourceId,
                WorkloadAzureResourceId = workload.Resource.AzureResourceId,
                SourceLabel = sourceLabel,
                ExpirationUtc = assertion.ExpirationUtc,
            });
        }

        return results
            .OrderBy(binding => binding.WorkloadAzureResourceId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(binding => binding.SourceLabel, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}