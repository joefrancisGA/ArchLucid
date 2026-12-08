using System.Net;

using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Pagination;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class PublicIpAssessmentProjection
{
    private const string PublicIpType = "Microsoft.Network/publicIPAddresses";
    private const string NsgType = "Microsoft.Network/networkSecurityGroups";

    public static PublicIpAssessmentResponse Build(
        AzureInventorySnapshotDetailReadModel snapshot, int page, int pageSize, CancellationToken cancellationToken)
    {
        AzureInventorySnapshotRecord header = snapshot.Header;
        // Only use rows owned by this snapshot. Never consume tags, Defender, identity, or operator-authored edges.
        AzureInventoryResourceRecord[] resources = snapshot.Resources
            .Where(row => row.TenantId == header.TenantId && row.SnapshotId == header.SnapshotId
                && row.ResourceRowId != Guid.Empty && !string.IsNullOrWhiteSpace(row.AzureResourceId))
            .ToArray();
        HashSet<Guid> ownedRows = resources.Select(row => row.ResourceRowId).ToHashSet();
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> properties = snapshot.Properties
            .Where(row => ownedRows.Contains(row.ResourceRowId)).ToLookup(row => row.ResourceRowId);
        InventoryReachabilityPathGraphSnapshot graph = InventoryReachabilityPathGraph.Build(new()
        {
            Header = header,
            Resources = resources,
            // The graph must see every public-access value, including contradictory and redacted aliases.
            // Preserve the existing stricter prefilter for unrelated NSG controls.
            Properties = properties.SelectMany(group => group
                    .Where(row => IsNsgControlProperty(row.PropertyKey))
                    .GroupBy(row => row.PropertyKey, StringComparer.OrdinalIgnoreCase)
                    .Where(values => !values.Any(row => row.IsRedacted)
                        && values.Select(row => row.PropertyValue).Distinct(StringComparer.Ordinal).Count() == 1)
                    .Select(values => values.First())
                    .Concat(group.Where(row => AzureInventoryPublicNetworkAccessResolver.IsPublicAccessProperty(row.PropertyKey))))
                .ToArray(),
            Relationships = snapshot.Relationships.Where(row => row.DeclaredConnectionId is null
                && row.ProvenanceKind == ProvenanceKind.ObservedFact
                && (IsPublicIpAttachment(row.RelationshipType, row.InferenceSource)
                    || row.RelationshipType == GraphEdgeTypes.ConnectsTo
                    && row.InferenceSource == GraphEdgeInferenceSources.InventoryNicSubnet)).ToArray(),
        });

        bool hasCaptureGaps = header.CaptureStatus != AzureInventoryCaptureStatus.Succeeded
            || header.WarningCount > 0 || header.ErrorCount > 0 || header.CapturedUtc is null
            || resources.Length != header.ResourceCount;
        string[] ids = graph.PublicIpArmIds
            .Where(id => IsResourceType(graph.ResourcesByArmId[id], PublicIpType))
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray();
        (page, pageSize) = PaginationDefaults.Normalize(page, pageSize);
        List<PublicIpAssessmentItem> items = [];
        foreach (string id in ids.Skip(PaginationDefaults.ToSkip(page, pageSize)).Take(pageSize))
        {
            cancellationToken.ThrowIfCancellationRequested();
            items.Add(Assess(graph, graph.ResourcesByArmId[id], properties, hasCaptureGaps));
        }

        return new PublicIpAssessmentResponse(
            header.SnapshotId, header.CapturedUtc, header.CaptureStatus.ToString(), hasCaptureGaps,
            "notAssessed", page, pageSize, ids.Length, items);
    }

    private static PublicIpAssessmentItem Assess(
        InventoryReachabilityPathGraphSnapshot graph,
        AzureInventoryResourceRecord publicIp,
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> properties,
        bool hasCaptureGaps)
    {
        string? address = ReadIpAddress(properties[publicIp.ResourceRowId]);
        List<PublicIpAssessmentEvidence> evidence = [Citation(publicIp, "publicIpInventory")];
        if (address is not null)
            evidence.Add(Citation(publicIp, "ipAddress"));

        string[] targetIds = ResolveAttachmentTargetIds(graph, publicIp, properties);

        // Attachment and public network controls describe stored configuration, not a live packet path.
        if (targetIds.Length == 1 && graph.ResourcesByArmId.TryGetValue(targetIds[0], out AzureInventoryResourceRecord? target)
            && !target.AzureResourceId.Equals(publicIp.AzureResourceId, StringComparison.OrdinalIgnoreCase)
            && !IsResourceType(target, PublicIpType)
            && !AzureInventoryNeverShowArmTypes.ShouldOmitResource(target.ResourceType, target.AzureResourceId))
        {
            evidence.Add(Citation(publicIp, "inventoryPublicIpAttachment"));
            evidence.Add(Citation(target, "attachmentTargetInventory"));

            if (graph.PublicNetworkAccessDisabledArmIds.Contains(target.AzureResourceId))
                evidence.Add(Citation(target, "publicNetworkAccessDisabled"));

            foreach (AzureInventoryResourceRecord nsg in FindAttachedNsgs(graph, target, properties).DistinctBy(row => row.ResourceRowId))
                if (HasStoredInboundDeny(graph, nsg))
                    evidence.Add(Citation(nsg, "inboundDenyRulePresent"));

            string intended = evidence.Any(item => item.Kind is "publicNetworkAccessDisabled" or "inboundDenyRulePresent")
                ? "restrictiveControlPresent" : "insufficientEvidence";
            return new PublicIpAssessmentItem(publicIp.AzureResourceId, address, "attached", target.AzureResourceId, intended, evidence);
        }

        bool noAttachmentObserved = targetIds.Length == 0 && !hasCaptureGaps && address is not null
            && !properties[publicIp.ResourceRowId].Any(HasPotentialAttachment)
            && string.IsNullOrWhiteSpace(publicIp.ParentResourceId);
        return new PublicIpAssessmentItem(publicIp.AzureResourceId, address,
            noAttachmentObserved ? "noAttachmentObserved" : "unknown", null,
            noAttachmentObserved ? "noAttachmentInEvidence" : "insufficientEvidence", evidence);
    }

    private static bool HasPotentialAttachment(AzureInventoryResourcePropertyReadModel row) =>
        (row.PropertyKey.Equals("ipConfiguration.id", StringComparison.OrdinalIgnoreCase)
            || row.PropertyKey.Equals("ipConfigurationId", StringComparison.OrdinalIgnoreCase)
            || row.PropertyKey.Equals("natGateway.id", StringComparison.OrdinalIgnoreCase)
            || row.PropertyKey.Equals("ipConfiguration", StringComparison.OrdinalIgnoreCase)
            || row.PropertyKey.Equals("natGateway", StringComparison.OrdinalIgnoreCase))
        && (row.IsRedacted || !string.IsNullOrWhiteSpace(row.PropertyValue)
            && !row.PropertyValue.Equals("null", StringComparison.OrdinalIgnoreCase));

    private static string? ReadIpAddress(IEnumerable<AzureInventoryResourcePropertyReadModel> rows)
    {
        string? address = null;
        foreach (AzureInventoryResourcePropertyReadModel row in rows.Where(
            item => item.PropertyKey.Equals("ipAddress", StringComparison.OrdinalIgnoreCase)))
        {
            if (row.IsRedacted || !IPAddress.TryParse(row.PropertyValue, out IPAddress? parsed)
                || row.PropertyValue!.Contains('%', StringComparison.Ordinal))
                return null;

            string current = parsed.ToString();
            if (address is not null && !string.Equals(address, current, StringComparison.Ordinal))
                return null;

            address = current;
        }

        return address;
    }

    private static IEnumerable<AzureInventoryResourceRecord> FindAttachedNsgs(
        InventoryReachabilityPathGraphSnapshot graph,
        AzureInventoryResourceRecord target,
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> properties)
    {
        // AKS node addresses use scale-set NIC ids (Microsoft.Compute/.../networkInterfaces/...),
        // not the standalone Microsoft.Network/networkInterfaces type.

        if (IsNetworkInterface(target))
        {
            if (TryGetNsg(graph, target.AzureResourceId) is { } directNsg)
                yield return directNsg;

            // A NIC may have multiple IP configurations. A subnet is only relevant here
            // when the stored NIC relationships unambiguously identify one subnet.
            string[] subnets = GetEdges(graph, target.AzureResourceId)
                .Where(edge => edge.InferenceSource == GraphEdgeInferenceSources.InventoryNicSubnet)
                .Select(edge => edge.ToNodeId).Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();

            if (subnets.Length == 1 && InventoryReachabilityPathGraph.IsSubnetNode(subnets[0])
                && TryGetNsg(graph, subnets[0]) is { } subnetNsg)
                yield return subnetNsg;

            Dictionary<string, string> nicPropertyBag = BuildPropertyBag(properties, target);

            foreach (AzureInventoryResourceRecord asgScopedNsg in FindNsgsWithInboundDenyForNicApplicationSecurityGroups(
                         graph,
                         AzureInventoryNicApplicationSecurityGroupReader.ReadArmIds(nicPropertyBag)))
            {
                yield return asgScopedNsg;
            }

            yield break;
        }

        if (IsNatGateway(target))
        {
            foreach (string subnetArmId in ReadNatGatewaySubnetArmIds(properties, target))
            {
                if (TryGetNsg(graph, subnetArmId) is { } natSubnetNsg)
                {
                    yield return natSubnetNsg;
                }
            }

            yield break;
        }

        if (!IsLoadBalancerOrApplicationGateway(target)
            && !IsAzureFirewall(target)
            && !IsSubnetFrontedGateway(target))
        {
            yield break;
        }

        foreach (string subnetArmId in ReadFrontendSubnetArmIds(properties, target))
        {
            if (TryGetNsg(graph, subnetArmId) is { } frontendSubnetNsg)
                yield return frontendSubnetNsg;
        }
    }

    private static IEnumerable<string> ReadFrontendSubnetArmIds(
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> properties,
        AzureInventoryResourceRecord target)
    {
        Dictionary<string, string> propertyBag = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourcePropertyReadModel row in properties[target.ResourceRowId])
        {
            if (row.IsRedacted || string.IsNullOrWhiteSpace(row.PropertyValue))
            {
                continue;
            }

            propertyBag[row.PropertyKey] = row.PropertyValue;
        }

        HashSet<string> subnetArmIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (string subnetId in AzureInventoryIndexedPropertyValueReader.ReadValues(
                     propertyBag,
                     "ipConfiguration.subnet.id"))
        {
            subnetArmIds.Add(ArmResourceIdNormalizer.Normalize(subnetId));
        }

        foreach (string subnetId in AzureInventoryIndexedPropertyValueReader.ReadValues(
                     propertyBag,
                     "managementIpConfiguration.subnet.id"))
        {
            subnetArmIds.Add(ArmResourceIdNormalizer.Normalize(subnetId));
        }

        foreach (string subnetArmId in subnetArmIds)
        {
            yield return subnetArmId;
        }
    }

    private static bool IsLoadBalancerOrApplicationGateway(AzureInventoryResourceRecord row) =>
        row.ResourceType.Contains("loadBalancers", StringComparison.OrdinalIgnoreCase)
        || row.ResourceType.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase);

    private static bool IsNatGateway(AzureInventoryResourceRecord row) =>
        row.ResourceType.Contains("natGateways", StringComparison.OrdinalIgnoreCase);

    private static bool IsAzureFirewall(AzureInventoryResourceRecord row) =>
        row.ResourceType.Contains("azureFirewalls", StringComparison.OrdinalIgnoreCase);

    private static bool IsSubnetFrontedGateway(AzureInventoryResourceRecord row) =>
        row.ResourceType.Contains("bastionHosts", StringComparison.OrdinalIgnoreCase)
        || row.ResourceType.Contains("virtualNetworkGateways", StringComparison.OrdinalIgnoreCase)
        || row.ResourceType.Contains("expressRouteGateways", StringComparison.OrdinalIgnoreCase);

    private static Dictionary<string, string> BuildPropertyBag(
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> properties,
        AzureInventoryResourceRecord target)
    {
        Dictionary<string, string> propertyBag = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourcePropertyReadModel row in properties[target.ResourceRowId])
        {
            if (row.IsRedacted || string.IsNullOrWhiteSpace(row.PropertyValue))
            {
                continue;
            }

            propertyBag[row.PropertyKey] = row.PropertyValue;
        }

        return propertyBag;
    }

    private static IEnumerable<AzureInventoryResourceRecord> FindNsgsWithInboundDenyForNicApplicationSecurityGroups(
        InventoryReachabilityPathGraphSnapshot graph,
        IReadOnlyList<string> nicApplicationSecurityGroupArmIds)
    {
        if (nicApplicationSecurityGroupArmIds.Count == 0)
        {
            yield break;
        }

        foreach (AzureInventoryResourceRecord candidate in graph.ResourcesByArmId.Values)
        {
            if (!IsResourceType(candidate, NsgType))
            {
                continue;
            }

            if (!graph.ReachabilityResourcesByArmId.TryGetValue(
                    ArmResourceIdNormalizer.Normalize(candidate.AzureResourceId),
                    out AzureInventoryReachabilityResourceProperties? nsgProperties))
            {
                continue;
            }

            if (!AzureInventoryNsgApplicationSecurityGroupInboundDenyMatcher.HasInboundDenyTargetingApplicationSecurityGroups(
                    nsgProperties.Properties,
                    nicApplicationSecurityGroupArmIds))
            {
                continue;
            }

            yield return candidate;
        }
    }

    private static IEnumerable<string> ReadNatGatewaySubnetArmIds(
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> properties,
        AzureInventoryResourceRecord target)
    {
        Dictionary<string, string> propertyBag = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourcePropertyReadModel row in properties[target.ResourceRowId])
        {
            if (row.IsRedacted || string.IsNullOrWhiteSpace(row.PropertyValue))
            {
                continue;
            }

            propertyBag[row.PropertyKey] = row.PropertyValue;
        }

        HashSet<string> subnetArmIds = new(StringComparer.OrdinalIgnoreCase);

        if (propertyBag.TryGetValue("subnets", out string? subnetsJson))
        {
            foreach (string subnetId in AzureInventoryJsonArmIdArrayReader.ReadArmIds(subnetsJson))
            {
                subnetArmIds.Add(ArmResourceIdNormalizer.Normalize(subnetId));
            }
        }

        foreach (string subnetId in AzureInventoryIndexedPropertyValueReader.ReadValues(propertyBag, "subnet.id"))
        {
            subnetArmIds.Add(ArmResourceIdNormalizer.Normalize(subnetId));
        }

        foreach (string subnetArmId in subnetArmIds)
        {
            yield return subnetArmId;
        }
    }

    private static AzureInventoryResourceRecord? TryGetNsg(InventoryReachabilityPathGraphSnapshot graph, string id)
    {
        string normalizedId = ArmResourceIdNormalizer.Normalize(id);

        if (!graph.ReachabilityResourcesByArmId.TryGetValue(normalizedId, out AzureInventoryReachabilityResourceProperties? scopedResource)
            || !TryReadPropertyIgnoreCase(scopedResource.Properties, "networkSecurityGroup.id", out string? nsgId))
        {
            return null;
        }

        return graph.ResourcesByArmId.TryGetValue(ArmResourceIdNormalizer.Normalize(nsgId), out AzureInventoryResourceRecord? nsg)
            && IsResourceType(nsg, NsgType) ? nsg : null;
    }

    private static bool TryReadPropertyIgnoreCase(
        IReadOnlyDictionary<string, string> properties,
        string propertyName,
        out string? value)
    {
        if (properties.TryGetValue(propertyName, out value) && !string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        foreach (KeyValuePair<string, string> entry in properties)
        {
            if (!entry.Key.Equals(propertyName, StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(entry.Value))
            {
                continue;
            }

            value = entry.Value;

            return true;
        }

        value = null;

        return false;
    }

    private static bool HasStoredInboundDeny(InventoryReachabilityPathGraphSnapshot graph, AzureInventoryResourceRecord nsg)
    {
        try
        {
            return AzureInventoryNsgSecurityRuleParser.Parse(graph.ReachabilityResourcesByArmId[nsg.AzureResourceId].Properties)
                .Any(rule => string.Equals(rule.Direction, "Inbound", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(rule.Access, "Deny", StringComparison.OrdinalIgnoreCase));
        }
        catch (InvalidOperationException)
        {
            // A malformed JSON member is not evidence of an effective denial.
            return false;
        }
    }

    private static string[] ResolveAttachmentTargetIds(
        InventoryReachabilityPathGraphSnapshot graph,
        AzureInventoryResourceRecord publicIp,
        ILookup<Guid, AzureInventoryResourcePropertyReadModel> properties)
    {
        string[] fromEdges = GetEdges(graph, publicIp.AzureResourceId)
            .Where(edge => IsPublicIpAttachment(edge.EdgeType, edge.InferenceSource))
            .Select(edge => edge.ToNodeId).Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();

        if (fromEdges.Length > 0)
        {
            return fromEdges;
        }

        HashSet<string> fromProperties = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourcePropertyReadModel row in properties[publicIp.ResourceRowId])
        {
            AzureInventoryPublicIpAttachmentParentResolver.TryCollectParentArmId(
                row.PropertyKey, row.PropertyValue, row.IsRedacted, fromProperties);
        }

        List<(string ResourceArmId, IReadOnlyDictionary<string, string> Properties)> reverseLookupResources = [];

        foreach (AzureInventoryResourceRecord resource in graph.ResourcesByArmId.Values)
        {
            Dictionary<string, string> propertyBag = new(StringComparer.OrdinalIgnoreCase);

            foreach (AzureInventoryResourcePropertyReadModel row in properties[resource.ResourceRowId])
            {
                if (row.IsRedacted || string.IsNullOrWhiteSpace(row.PropertyValue))
                {
                    continue;
                }

                propertyBag[row.PropertyKey] = row.PropertyValue;
            }

            reverseLookupResources.Add((resource.AzureResourceId, propertyBag));
        }

        AzureInventoryPublicIpReverseNicAttachmentResolver.CollectNicParentsReferencingPublicIp(
            publicIp.AzureResourceId,
            reverseLookupResources,
            fromProperties);

        return fromProperties
            .Where(armId => graph.ResourcesByArmId.ContainsKey(armId))
            .OrderBy(armId => armId, StringComparer.OrdinalIgnoreCase)
            .Take(2)
            .ToArray();
    }

    private static IEnumerable<PrivilegePathEdge> GetEdges(InventoryReachabilityPathGraphSnapshot graph, string id) =>
        graph.OutgoingEdges.TryGetValue(id, out List<PrivilegePathEdge>? edges) ? edges : [];

    private static bool IsPublicIpAttachment(string edgeType, string? inferenceSource) =>
        edgeType == GraphEdgeTypes.Exposes && inferenceSource == GraphEdgeInferenceSources.InventoryPublicIp;

    private static bool IsResourceType(AzureInventoryResourceRecord row, string type) =>
        string.Equals(row.ResourceType, type, StringComparison.OrdinalIgnoreCase);

    private static bool IsNetworkInterface(AzureInventoryResourceRecord row) =>
        IsResourceType(row, "Microsoft.Network/networkInterfaces")
        || row.AzureResourceId.Contains("/networkInterfaces/", StringComparison.OrdinalIgnoreCase);

    private static PublicIpAssessmentEvidence Citation(AzureInventoryResourceRecord row, string kind) =>
        new(row.ResourceRowId, kind, nameof(ProvenanceKind.ObservedFact));

    private static bool IsNsgControlProperty(string key) =>
        key.Equals("networkSecurityGroup.id", StringComparison.OrdinalIgnoreCase)
        || key.Equals("securityRules", StringComparison.OrdinalIgnoreCase)
        || key.StartsWith(InventoryDiagramNodeRelationshipPropertyKeys.NsgRulePrefix, StringComparison.OrdinalIgnoreCase);
}
