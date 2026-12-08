using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class PrivilegePathMaterializer
{
    public static IReadOnlyList<SecurityEvidencePathHopRecord> BuildHopRecords(
        Guid tenantId,
        Guid pathId,
        Guid snapshotId,
        IReadOnlyList<PrivilegePathEdge> hops,
        IReadOnlyDictionary<string, AzureInventoryResourceRecord>? resourcesByArmId = null)
    {
        List<SecurityEvidencePathHopRecord> records = [];

        for (int index = 0; index < hops.Count; index++)
        {
            PrivilegePathEdge hop = hops[index];

            // Only anchor this hop to an exact resource in the same captured snapshot.
            // Missing/non-resource endpoints must remain unassigned, not inferred.
            Guid? cloudResourceId = null;

            if (resourcesByArmId is not null
                && resourcesByArmId.TryGetValue(hop.ToNodeId, out AzureInventoryResourceRecord? resource)
                && resource.CloudResourceId is Guid resourceId
                && resourceId != Guid.Empty)
            {
                cloudResourceId = resourceId;
            }

            records.Add(new SecurityEvidencePathHopRecord
            {
                HopRowId = Guid.NewGuid(),
                PathId = pathId,
                TenantId = tenantId,
                HopOrdinal = index + 1,
                FromNodeId = hop.FromNodeId,
                ToNodeId = hop.ToNodeId,
                EdgeType = hop.EdgeType,
                ProvenanceKind = hop.ProvenanceKind,
                HopConfidenceBand = MapConfidenceBand(hop),
                CloudResourceId = cloudResourceId,
                InferenceSource = string.IsNullOrWhiteSpace(hop.InferenceSource)
                    ? MapInferenceSource(hop.EdgeType)
                    : hop.InferenceSource,
                EvidenceReference = $"snapshot:{snapshotId:D}:{hop.EdgeType}:{hop.FromNodeId}->{hop.ToNodeId}"
                    + (hop.EdgeType == GraphEdgeTypes.HasRole && hop.RoleDefinitionId is not null
                        ? ":role-definition:" + Uri.EscapeDataString(hop.RoleDefinitionId)
                        : string.Empty),
            });
        }

        return records;
    }

    private static PathConfidenceBand MapConfidenceBand(PrivilegePathEdge hop)
    {
        // LLM-inferred hops must never materialize as Confirmed (truth-kernel / ProvenanceKindRules).
        if (hop.ProvenanceKind == ProvenanceKind.AiInference)
        {
            return PathConfidenceBand.Possible;
        }

        if (hop.EdgeType == "unknown-role-actions"
            || hop.InferenceSource == GraphEdgeInferenceSources.PimEligibilityUnknown
            || (hop.EdgeType == GraphEdgeTypes.CanReach
                && string.Equals(
                    hop.InferenceSource,
                    SecureNowArchitectConstants.InsufficientEvidenceDnsHopEdgeType,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return PathConfidenceBand.InsufficientEvidence;
        }

        if (hop.ProvenanceKind == ProvenanceKind.ObservedFact)
        {
            return PathConfidenceBand.Confirmed;
        }

        if (hop.ProvenanceKind == ProvenanceKind.DerivedFact)
        {
            return PathConfidenceBand.Probable;
        }

        return PathConfidenceBand.Possible;
    }

    private static string MapInferenceSource(string edgeType) =>
        edgeType switch
        {
            GraphEdgeTypes.HasRole => GraphEdgeInferenceSources.InventoryRbacAssignment,
            GraphEdgeTypes.UsesIdentity => GraphEdgeInferenceSources.InventoryUsesIdentity,
            GraphEdgeTypes.CanRead or GraphEdgeTypes.CanWrite => GraphEdgeInferenceSources.InventoryRbacDataPlaneMap,
            GraphEdgeTypes.CanAssume => GraphEdgeInferenceSources.InventoryUsesIdentity,
            GraphEdgeTypes.CanControlCode => GraphEdgeInferenceSources.InventoryControlToDataConversion,
            GraphEdgeTypes.CanAddCredential => GraphEdgeInferenceSources.InventoryAddCredential,
            GraphEdgeTypes.CanGrantRole => GraphEdgeInferenceSources.InventoryGrantRole,
            GraphEdgeTypes.CanReach => GraphEdgeInferenceSources.InventoryPeReachableTarget,
            GraphEdgeTypes.MemberOf => GraphEdgeInferenceSources.InventoryEntraGroupMembership,
            GraphEdgeTypes.InfluencedBy => GraphEdgeInferenceSources.HumanDeclaredInfluenceAssertion,
            "unknown-role-actions" => GraphEdgeInferenceSources.InventoryRbacAssignment,
            _ => SecureNowArchitectConstants.SourceSystem,
        };
}
