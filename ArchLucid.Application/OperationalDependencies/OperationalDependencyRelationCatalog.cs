using System.Collections.Immutable;

using ArchLucid.Core.AzureExtractor;
using ArchLucid.KnowledgeGraph;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Only source relations whose captured direction means dependent to prerequisite are projected.</summary>
internal static class OperationalDependencyRelationCatalog
{
    private static readonly ImmutableArray<(string Association, OperationalDependencyKind Kind)> InventoryMappings =
    [
        (AzureInventoryRelationshipAssociationTypes.ObservedDependency, OperationalDependencyKind.Service),
        (AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet, OperationalDependencyKind.NetworkAttachment),
        (AzureInventoryRelationshipAssociationTypes.VmToNic, OperationalDependencyKind.NetworkAttachment),
        (AzureInventoryRelationshipAssociationTypes.NicToSubnet, OperationalDependencyKind.NetworkAttachment),
        (AzureInventoryRelationshipAssociationTypes.PeToSubnet, OperationalDependencyKind.NetworkAttachment),
        (AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget, OperationalDependencyKind.PrivateEndpointTarget),
        (AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup, OperationalDependencyKind.DnsConfiguration),
        (AzureInventoryRelationshipAssociationTypes.AdfLinkedService, OperationalDependencyKind.Data),
        (AzureInventoryRelationshipAssociationTypes.SynapseLinkedService, OperationalDependencyKind.Data),
        (AzureInventoryRelationshipAssociationTypes.ServiceConnectorLink, OperationalDependencyKind.ExternalIntegration),
    ];

    internal static OperationalDependencyKind? Resolve(
        string relationshipType, string? inferenceSource, bool allowArchitectureRelations)
    {
        if (allowArchitectureRelations)
        {
            if (Same(relationshipType, GraphEdgeTypes.DependsOn))
                return OperationalDependencyKind.Service;
            if (Same(relationshipType, GraphEdgeTypes.UsesIdentity))
                return OperationalDependencyKind.Identity;
        }

        foreach ((string association, OperationalDependencyKind kind) in InventoryMappings)
        {
            if (Same(relationshipType, association))
                return kind;

            // Sql inventory can store a generic graph type with the original capture rule in InferenceSource.
            // Both fields must match the same known directional association.
            if (inferenceSource is not null
                && AzureInventoryRelationshipAssociationTypes.TryGet(association, out var definition)
                && definition is not null && Same(relationshipType, definition.DefaultGraphEdgeType)
                && Same(inferenceSource, definition.DefaultInferenceSource))
            {
                return kind;
            }
        }

        return null;
    }

    internal static bool CanRepresent(OperationalDependencySource source, OperationalDependencyKind kind) =>
        InventoryMappings.Any(mapping => mapping.Kind == kind)
        || (source == OperationalDependencySource.ArchitectureGraph
            && kind is OperationalDependencyKind.Service or OperationalDependencyKind.Identity);

    private static bool Same(string left, string right) => left.Equals(right, StringComparison.OrdinalIgnoreCase);
}
