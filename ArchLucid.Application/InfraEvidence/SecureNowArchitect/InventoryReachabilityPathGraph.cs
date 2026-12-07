using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using Access = ArchLucid.Core.InfraEvidence.AzureInventoryPublicNetworkAccessResolver.ObservedPublicAccess;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class InventoryReachabilityPathGraph
{
    // Relationship types may be persisted with catalog casing (EXPOSES) or legacy lowercase (exposes).
    private static readonly Dictionary<string, string> CanonicalTraversableEdgeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [GraphEdgeTypes.Exposes] = GraphEdgeTypes.Exposes,
        [GraphEdgeTypes.RoutesTo] = GraphEdgeTypes.RoutesTo,
        [GraphEdgeTypes.ConnectsTo] = GraphEdgeTypes.ConnectsTo,
        [GraphEdgeTypes.DependsOn] = GraphEdgeTypes.DependsOn,
        [GraphEdgeTypes.Contains] = GraphEdgeTypes.Contains,
    };

    public static InventoryReachabilityPathGraphSnapshot Build(
        AzureInventorySnapshotDetailReadModel snapshot,
        SecureNowAnalysisSnapshot? analysisSnapshot = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Dictionary<string, List<PrivilegePathEdge>> outgoing = new(StringComparer.OrdinalIgnoreCase);
        SecureNowAnalysisSnapshot indexes = analysisSnapshot ?? new SecureNowAnalysisSnapshot(snapshot);
        IReadOnlyDictionary<string, AzureInventoryResourceRecord> resourcesByArmId = indexes.ResourcesByArmId;
        IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryTagReadModel>> tagsByResourceRowId = indexes.TagsByResourceRowId;
        IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryResourcePropertyReadModel>> propertiesByResourceRowId = indexes.PropertiesByResourceRowId;

        // The topology projection can collapse resource rows and discard their disagreements.
        // Resolve public access using the same scoped capture before that information is lost.
        ILookup<string, Guid> observedRowIdsByArmId = indexes.EvidenceSnapshot.Resources.ToLookup(
            row => ArmResourceIdNormalizer.Normalize(row.AzureResourceId), row => row.ResourceRowId, StringComparer.OrdinalIgnoreCase);
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> publicAccessRowsByResourceId = indexes.EvidenceSnapshot.Properties
            .Where(row => AzureInventoryPublicNetworkAccessResolver.IsPublicAccessProperty(row.PropertyKey))
            .ToLookup(row => row.ResourceRowId);

        HashSet<string> subnetsWithNsgAllowRule = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> publicIpArmIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> publicNetworkAccessArmIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> publicNetworkAccessDisabledArmIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> privateEndpointOnlyArmIds = new(StringComparer.OrdinalIgnoreCase);
        List<AzureInventoryVnetCustomDnsResourceProperties> virtualNetworkProperties = [];

        AzureInventoryPrivateEndpointDnsJoinIndex dnsJoinIndex =
            AzureInventoryPrivateEndpointDnsJoinIndex.Build(
                snapshot.Relationships.Select(static relationship =>
                    new AzureInventoryRelationshipArmTriple(
                        relationship.FromAzureResourceId,
                        relationship.ToAzureResourceId,
                        relationship.InferenceSource)));

        Dictionary<string, AzureInventoryReachabilityResourceProperties> reachabilityResourcesByArmId = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourceRecord resource in resourcesByArmId.Values)
        {
            if (resource.ResourceType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase))
            {
                publicIpArmIds.Add(resource.AzureResourceId);
            }

            Dictionary<string, string> propertyBag = BuildPropertyBag(
                resource.ResourceRowId,
                propertiesByResourceRowId);

            reachabilityResourcesByArmId[resource.AzureResourceId] = new AzureInventoryReachabilityResourceProperties
            {
                ResourceType = resource.ResourceType,
                Properties = propertyBag,
            };

            if (resource.ResourceType.Contains("virtualNetworks", StringComparison.OrdinalIgnoreCase)
                && !resource.AzureResourceId.Contains("/subnets/", StringComparison.OrdinalIgnoreCase))
            {
                virtualNetworkProperties.Add(new AzureInventoryVnetCustomDnsResourceProperties
                {
                    AzureResourceId = resource.AzureResourceId,
                    ResourceType = resource.ResourceType,
                    Properties = propertyBag,
                });
            }

            string normalizedArmId = ArmResourceIdNormalizer.Normalize(resource.AzureResourceId);
            Access publicAccess = normalizedArmId.Length == 0
                ? Access.Unknown : ResolvePublicAccess(observedRowIdsByArmId[normalizedArmId], publicAccessRowsByResourceId);
            if (publicAccess == Access.Enabled)
            {
                publicNetworkAccessArmIds.Add(resource.AzureResourceId);
            }
            else if (publicAccess == Access.Disabled)
            {
                publicNetworkAccessDisabledArmIds.Add(resource.AzureResourceId);
                if (AzureInventoryPublicNetworkAccessResolver.ResolvePrivateEndpointApproval(propertyBag)
                    == AzureInventoryPublicNetworkAccessResolver.PrivateEndpointApproval.Approved)
                {
                    privateEndpointOnlyArmIds.Add(resource.AzureResourceId);
                }
            }
        }

        foreach (AzureInventoryResourceRelationshipReadModel relationship in snapshot.Relationships)
        {
            if (!CanonicalTraversableEdgeTypes.TryGetValue(relationship.RelationshipType, out string? edgeType))
            {
                continue;
            }

            if (string.Equals(relationship.InferenceSource, GraphEdgeInferenceSources.InventoryPeReachableTarget,
                    StringComparison.OrdinalIgnoreCase)
                && InventoryPrivateFlowVerdict.Evaluate(dnsJoinIndex, relationship.FromAzureResourceId,
                    relationship.ToAzureResourceId, reachabilityResourcesByArmId) == AzurePrivateConnectivityState.Blocked)
            {
                continue;
            }

            if (edgeType == GraphEdgeTypes.RoutesTo)
            {
                subnetsWithNsgAllowRule.Add(relationship.FromAzureResourceId);
            }

            AddEdge(
                outgoing,
                new PrivilegePathEdge
                {
                    FromNodeId = relationship.FromAzureResourceId,
                    ToNodeId = relationship.ToAzureResourceId,
                    EdgeType = edgeType,
                    ProvenanceKind = relationship.ProvenanceKind,
                    InferenceSource = relationship.InferenceSource,
                    RoleName = null,
                });
        }

        foreach (string resourceArmId in publicNetworkAccessArmIds)
        {
            AddEdge(
                outgoing,
                new PrivilegePathEdge
                {
                    FromNodeId = SecureNowArchitectConstants.InternetPublicExposureNodeId,
                    ToNodeId = resourceArmId,
                    EdgeType = SecureNowArchitectConstants.PublicNetworkAccessHopEdgeType,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    RoleName = null,
                });
        }

        AzureInventoryVnetCustomDnsIndex customDnsIndex =
            AzureInventoryVnetCustomDnsIndex.Build(virtualNetworkProperties);

        IReadOnlyList<AzureInventoryRelationshipArmTriple> reachabilityRelationships =
            snapshot.Relationships.Select(static relationship =>
                new AzureInventoryRelationshipArmTriple(
                    relationship.FromAzureResourceId,
                    relationship.ToAzureResourceId,
                    relationship.InferenceSource)).ToList();

        AzureInventoryReachabilityEdgeControlIndex edgeControlIndex =
            AzureInventoryReachabilityEdgeControlIndex.Build(
                reachabilityRelationships,
                reachabilityResourcesByArmId);

        IReadOnlyDictionary<string, string> subnetToFirewallArmId =
            AzureInventoryReachabilityEdgeControlEvaluator.BuildSubnetToFirewallArmIdMap(
                reachabilityRelationships,
                reachabilityResourcesByArmId);

        PrivilegePathGraphEdgeSorter.SortOutgoingEdges(outgoing);

        return new InventoryReachabilityPathGraphSnapshot
        {
            OutgoingEdges = outgoing,
            ResourcesByArmId = resourcesByArmId,
            TagsByResourceRowId = tagsByResourceRowId,
            SubnetsWithNsgAllowRule = subnetsWithNsgAllowRule,
            PublicIpArmIds = publicIpArmIds,
            PublicNetworkAccessArmIds = publicNetworkAccessArmIds,
            PublicNetworkAccessDisabledArmIds = publicNetworkAccessDisabledArmIds,
            PrivateEndpointOnlyArmIds = privateEndpointOnlyArmIds,
            PrivateIntegratedComputeArmIds = dnsJoinIndex.ComputeToVnetArmIds.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase),
            DnsJoinIndex = dnsJoinIndex,
            CustomDnsIndex = customDnsIndex,
            EdgeControlIndex = edgeControlIndex,
            ReachabilityResourcesByArmId = reachabilityResourcesByArmId,
            SubnetToFirewallArmId = subnetToFirewallArmId,
        };
    }

    public static bool IsEdgeApplianceNode(
        string nodeId,
        IReadOnlyDictionary<string, AzureInventoryResourceRecord> resourcesByArmId)
    {
        if (!resourcesByArmId.TryGetValue(nodeId, out AzureInventoryResourceRecord? resource))
        {
            return nodeId.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase)
                   || nodeId.Contains("frontDoors", StringComparison.OrdinalIgnoreCase)
                   || nodeId.Contains("azureFirewalls", StringComparison.OrdinalIgnoreCase);
        }

        return resource.ResourceType.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase)
               || resource.ResourceType.Contains("frontDoors", StringComparison.OrdinalIgnoreCase)
               || resource.ResourceType.Contains("azureFirewalls", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPeReachablePrivateHop(PrivilegePathEdge hop) =>
        string.Equals(
            hop.InferenceSource,
            GraphEdgeInferenceSources.InventoryPeReachableTarget,
            StringComparison.OrdinalIgnoreCase);

    public static bool IsReachabilityAsset(string? resourceType)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        return resourceType.Contains("storageAccounts", StringComparison.OrdinalIgnoreCase)
               || resourceType.Contains("servers", StringComparison.OrdinalIgnoreCase)
               || resourceType.Contains("vaults", StringComparison.OrdinalIgnoreCase)
               || resourceType.Contains("sites", StringComparison.OrdinalIgnoreCase)
               || resourceType.Contains("managedClusters", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsSubnetNode(string nodeId) =>
        nodeId.Contains("/subnets/", StringComparison.OrdinalIgnoreCase);

    private static Access ResolvePublicAccess(
        IEnumerable<Guid> observedResourceRowIds,
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> publicAccessRowsByResourceId)
    {
        Access agreed = Access.Unknown;
        foreach (Guid rowId in observedResourceRowIds)
        {
            Access current = AzureInventoryPublicNetworkAccessResolver.ResolvePublicAccessFromRows(publicAccessRowsByResourceId[rowId]);
            if (current == Access.Unknown || (agreed != Access.Unknown && agreed != current))
                return Access.Unknown;

            agreed = current;
        }

        return agreed;
    }

    private static Dictionary<string, string> BuildPropertyBag(
        Guid resourceRowId,
        IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryResourcePropertyReadModel>> propertiesByResourceRowId)
    {
        Dictionary<string, string> propertyBag = new(StringComparer.OrdinalIgnoreCase);

        if (!propertiesByResourceRowId.TryGetValue(resourceRowId, out IReadOnlyList<AzureInventoryResourcePropertyReadModel>? properties))
        {
            return propertyBag;
        }

        foreach (AzureInventoryResourcePropertyReadModel property in properties)
        {
            if (string.IsNullOrWhiteSpace(property.PropertyKey))
            {
                continue;
            }

            propertyBag[property.PropertyKey] = property.PropertyValue ?? string.Empty;
        }

        return propertyBag;
    }

    private static void AddEdge(
        Dictionary<string, List<PrivilegePathEdge>> outgoing,
        PrivilegePathEdge edge)
    {
        if (!outgoing.TryGetValue(edge.FromNodeId, out List<PrivilegePathEdge>? edges))
        {
            edges = [];
            outgoing[edge.FromNodeId] = edges;
        }

        edges.Add(edge);
    }
}

internal sealed class InventoryReachabilityPathGraphSnapshot
{
    public IReadOnlyDictionary<string, List<PrivilegePathEdge>> OutgoingEdges
    {
        get;
        init;
    } = new Dictionary<string, List<PrivilegePathEdge>>();

    public IReadOnlyDictionary<string, AzureInventoryResourceRecord> ResourcesByArmId
    {
        get;
        init;
    } = new Dictionary<string, AzureInventoryResourceRecord>();

    public IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryTagReadModel>> TagsByResourceRowId
    {
        get;
        init;
    } = new Dictionary<Guid, IReadOnlyList<AzureInventoryTagReadModel>>();

    public IReadOnlySet<string> SubnetsWithNsgAllowRule
    {
        get;
        init;
    } = new HashSet<string>();

    public IReadOnlySet<string> PublicIpArmIds
    {
        get;
        init;
    } = new HashSet<string>();

    public IReadOnlySet<string> PublicNetworkAccessArmIds
    {
        get;
        init;
    } = new HashSet<string>();

    public IReadOnlySet<string> PublicNetworkAccessDisabledArmIds
    {
        get;
        init;
    } = new HashSet<string>();

    public IReadOnlySet<string> PrivateEndpointOnlyArmIds
    {
        get;
        init;
    } = new HashSet<string>();

    public IReadOnlySet<string> PrivateIntegratedComputeArmIds
    {
        get;
        init;
    } = new HashSet<string>();

    public AzureInventoryPrivateEndpointDnsJoinIndex? DnsJoinIndex
    {
        get;
        init;
    }

    public AzureInventoryVnetCustomDnsIndex? CustomDnsIndex
    {
        get;
        init;
    }

    public AzureInventoryReachabilityEdgeControlIndex? EdgeControlIndex
    {
        get;
        init;
    }

    public IReadOnlyDictionary<string, AzureInventoryReachabilityResourceProperties> ReachabilityResourcesByArmId
    {
        get;
        init;
    } = new Dictionary<string, AzureInventoryReachabilityResourceProperties>();

    public IReadOnlyDictionary<string, string> SubnetToFirewallArmId
    {
        get;
        init;
    } = new Dictionary<string, string>();
}
