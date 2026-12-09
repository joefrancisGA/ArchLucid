using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Maps snapshot rows to hub AI workload exposure (FND-185 / FND-186).</summary>
public static class CloudResourceAiWorkloadExposureMapper
{
    public static CloudResourceAiWorkloadExposureSection? TryMap(
        AzureInventoryResourceRecord? resourceRow,
        IReadOnlyList<AzureInventoryResourceRelationshipReadModel> relationships)
    {
        if (resourceRow is null || string.IsNullOrWhiteSpace(resourceRow.ResourceType))
        {
            return null;
        }

        if (!AzureAiWorkloadClassifier.TryClassify(resourceRow.ResourceType, out AzureAiWorkloadKind kind))
        {
            return null;
        }

        AzureAiWorkloadRecord workload = new()
        {
            Resource = resourceRow,
            Kind = kind,
        };

        AzureAiWorkloadIdentityBinding binding = AzureAiWorkloadIdentityBinder.BindOne(workload, relationships);

        return new CloudResourceAiWorkloadExposureSection
        {
            AiWorkloadKind = AzureAiWorkloadKindWireNames.FromKind(kind),
            HasIdentityBinding = binding.HasIdentityBinding,
            IdentityAzureResourceId = binding.IdentityNodeId,
            IdentityBindingProvenance = binding.BindingProvenance?.ToString(),
            EntraDirectGroupNodeIds = binding.EntraDirectGroupNodeIds.Count == 0
                ? null
                : binding.EntraDirectGroupNodeIds,
        };
    }
}