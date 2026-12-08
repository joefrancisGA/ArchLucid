namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Detects inventory data-flow floor gaps when evidenced sources, movement edges, or store-reaching hops
///     are absent from the painted canvas (inventory FND-190).
/// </summary>
public static class AzureInventoryDataFlowFloorOracle
{
    public static IReadOnlyList<AzureInventoryDataFlowFloorGap> FindGaps(
        IReadOnlyList<AzureInventoryDataFlowFloorResource> resources,
        IReadOnlyList<AzureInventoryDataFlowFloorRelationship> relationships,
        IReadOnlySet<string> canvasNodeIds,
        IReadOnlySet<string> paintedEdgeKeys)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(relationships);
        ArgumentNullException.ThrowIfNull(canvasNodeIds);
        ArgumentNullException.ThrowIfNull(paintedEdgeKeys);

        List<AzureInventoryDataFlowFloorGap> gaps = [];

        foreach (AzureInventoryDataFlowFloorResource resource in resources)
        {
            if (!IsRequiredSourceCard(resource))
            {
                continue;
            }

            if (canvasNodeIds.Contains(resource.ResourceId))
            {
                continue;
            }

            gaps.Add(
                new AzureInventoryDataFlowFloorGap
                {
                    Kind = AzureInventoryDataFlowFloorGapKind.SourceCard,
                    Caption = AzureInventoryDataFlowFloorCaptions.InsufficientEvidence,
                    SubjectId = resource.ResourceId,
                });
        }

        foreach (AzureInventoryDataFlowFloorRelationship relationship in relationships)
        {
            if (!AzureInventoryDataFlowEvidenceCatalog.IncludeOnDataFlow(
                    relationship.AssociationType,
                    relationship.InferenceSource))
            {
                continue;
            }

            if (!AzureInventoryDataFlowEvidenceCatalog.TryGetDataFlowEvidence(
                    relationship.AssociationType,
                    out AzureInventoryDataFlowEvidenceAssociation? evidence)
                || evidence is null)
            {
                continue;
            }

            string edgeKey = BuildEdgeKey(
                relationship.FromResourceId,
                relationship.AssociationType,
                relationship.ToResourceId);

            if (paintedEdgeKeys.Contains(edgeKey))
            {
                continue;
            }

            AzureInventoryDataFlowFloorGapKind gapKind = ClassifyUnpaintedEdge(evidence.Family, relationship);

            gaps.Add(
                new AzureInventoryDataFlowFloorGap
                {
                    Kind = gapKind,
                    Caption = AzureInventoryDataFlowFloorCaptions.InsufficientEvidence,
                    SubjectId = relationship.FromResourceId,
                    AssociationType = relationship.AssociationType,
                    RelatedResourceId = relationship.ToResourceId,
                });
        }

        return gaps;
    }

    public static string BuildEdgeKey(string fromResourceId, string associationType, string toResourceId)
    {
        return $"{fromResourceId}|{associationType}|{toResourceId}";
    }

    private static bool IsRequiredSourceCard(AzureInventoryDataFlowFloorResource resource)
    {
        if (resource.IsExternalSource)
        {
            return true;
        }

        AzureInventoryDataFlowStage? stage =
            AzureInventoryDataFlowStageResolver.Resolve(resource.ArmType, isExternalSource: false);

        return stage == AzureInventoryDataFlowStage.Source;
    }

    private static AzureInventoryDataFlowFloorGapKind ClassifyUnpaintedEdge(
        AzureInventoryDataFlowEvidenceFamily family,
        AzureInventoryDataFlowFloorRelationship relationship)
    {
        if (family == AzureInventoryDataFlowEvidenceFamily.DeclaredMovement)
        {
            return AzureInventoryDataFlowFloorGapKind.MovementEdge;
        }

        if (family == AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath
            && (IsDataStoreArmType(relationship.FromArmType) || IsDataStoreArmType(relationship.ToArmType)))
        {
            return AzureInventoryDataFlowFloorGapKind.StoreReachHop;
        }

        if (family == AzureInventoryDataFlowEvidenceFamily.StructuralNetworkPath)
        {
            return AzureInventoryDataFlowFloorGapKind.StoreReachHop;
        }

        return AzureInventoryDataFlowFloorGapKind.MovementEdge;
    }

    private static bool IsDataStoreArmType(string? armType)
    {
        if (string.IsNullOrWhiteSpace(armType))
        {
            return false;
        }

        string normalized = armType.Trim();

        if (normalized.StartsWith("Microsoft.Storage/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalized.StartsWith("Microsoft.Sql/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalized.StartsWith("Microsoft.DocumentDB/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalized.StartsWith("Microsoft.DBfor", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalized.StartsWith("Microsoft.Search/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalized.StartsWith("Microsoft.ServiceBus/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalized.StartsWith("Microsoft.EventHub/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }
}