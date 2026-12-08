using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Fail-soft Entra group membership companion for AI workload identity bindings (FND-186 optional).</summary>
public static class AzureAiWorkloadIdentityEntraCompanionExpander
{
    public static AzureAiWorkloadIdentityBinding Apply(
        AzureAiWorkloadIdentityBinding binding,
        IReadOnlyList<AzureInventoryResourceRelationshipReadModel> relationships)
    {
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentNullException.ThrowIfNull(relationships);

        if (!binding.HasIdentityBinding || string.IsNullOrWhiteSpace(binding.IdentityNodeId))
        {
            return binding;
        }

        IReadOnlyList<string> groupNodeIds = ListDirectEntraGroupNodeIds(binding.IdentityNodeId, relationships);

        if (groupNodeIds.Count == 0)
        {
            return binding;
        }

        return new AzureAiWorkloadIdentityBinding
        {
            Workload = binding.Workload,
            HasIdentityBinding = binding.HasIdentityBinding,
            IdentityNodeId = binding.IdentityNodeId,
            BindingProvenance = binding.BindingProvenance,
            EntraDirectGroupNodeIds = groupNodeIds,
        };
    }

    public static IReadOnlyList<string> ListDirectEntraGroupNodeIds(
        string? identityNodeId,
        IReadOnlyList<AzureInventoryResourceRelationshipReadModel> relationships)
    {
        ArgumentNullException.ThrowIfNull(relationships);

        if (string.IsNullOrWhiteSpace(identityNodeId))
        {
            return [];
        }

        string memberNodeId = identityNodeId.Trim();

        if (!memberNodeId.StartsWith(AzureInventoryPrincipalNodeId.Prefix, StringComparison.Ordinal))
        {
            return [];
        }

        return relationships
            .Where(relationship =>
                relationship.RelationshipType.Equals(GraphEdgeTypes.MemberOf, StringComparison.OrdinalIgnoreCase)
                && relationship.FromAzureResourceId.Equals(memberNodeId, StringComparison.OrdinalIgnoreCase))
            .Select(relationship => relationship.ToAzureResourceId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(groupNodeId => groupNodeId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}