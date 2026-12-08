using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

internal static class AzureAiWorkloadIdentityBindingApiMapper
{
    public static AzureAiWorkloadIdentityBindingSummary Map(AzureAiWorkloadIdentityBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);

        return new AzureAiWorkloadIdentityBindingSummary
        {
            AzureResourceId = binding.Workload.Resource.AzureResourceId,
            AiWorkloadKind = AzureAiWorkloadKindWireNames.FromKind(binding.Workload.Kind),
            HasIdentityBinding = binding.HasIdentityBinding,
            IdentityAzureResourceId = binding.IdentityNodeId,
            IdentityBindingProvenance = binding.BindingProvenance?.ToString(),
            EntraDirectGroupNodeIds = binding.EntraDirectGroupNodeIds.Count == 0
                ? null
                : binding.EntraDirectGroupNodeIds,
        };
    }

    public static AzureAiWorkloadIdentityBindingSummary MapFromRecord(AzureAiWorkloadIdentityBindingRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return new AzureAiWorkloadIdentityBindingSummary
        {
            AzureResourceId = record.WorkloadAzureResourceId,
            AiWorkloadKind = record.AiWorkloadKind,
            HasIdentityBinding = record.HasIdentityBinding,
            IdentityAzureResourceId = record.IdentityAzureResourceId,
            IdentityBindingProvenance = record.IdentityBindingProvenance,
            EntraDirectGroupNodeIds = record.EntraDirectGroupNodeIds.Count == 0
                ? null
                : record.EntraDirectGroupNodeIds,
        };
    }
}