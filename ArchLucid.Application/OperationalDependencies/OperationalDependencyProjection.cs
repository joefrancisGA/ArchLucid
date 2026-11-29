using System.Globalization;

using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Contracts.Serialization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Inventory;

namespace ArchLucid.Application.OperationalDependencies;

internal static class OperationalDependencyProjection
{
    internal const string KindProperty = "operational.kind";
    internal const string CriticalityProperty = "operational.criticality";
    internal const string RequirementProperty = "operational.requirement";
    internal const string ConditionProperty = "operational.activationCondition";
    internal const string AlternativeProperty = "operational.alternativeRole";
    internal const string GroupProperty = "operational.alternativeGroup";

    internal static OperationalDependencyGraph FromArchitecture(
        OperationalDependencyScope scope, GraphSnapshot graph, CancellationToken cancellationToken)
    {
        OperationalDependencySnapshot source = new(OperationalDependencySource.ArchitectureGraph,
            graph.GraphSnapshotId, graph.SchemaVersion.ToString(CultureInfo.InvariantCulture), graph.CreatedUtc);
        Dictionary<string, string> ids = new(StringComparer.OrdinalIgnoreCase);
        List<OperationalDependencyNode> nodes = [];
        List<OperationalDependencyEdge> edges = [];
        HashSet<string> ambiguousIds = new(StringComparer.OrdinalIgnoreCase);
        foreach (GraphNode node in graph.Nodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(node.NodeId))
                continue;

            bool inventoryOverlay = IsInventoryOverlay(node);
            OperationalDependencyNodeKind? declaredKind = inventoryOverlay
                ? null : Named<OperationalDependencyNodeKind>(node.Properties.GetValueOrDefault(KindProperty));
            if (declaredKind is null && !node.NodeType.Equals(GraphNodeTypes.TopologyResource, StringComparison.Ordinal))
                continue;

            string? armId = AzureKey(node.Properties.GetValueOrDefault("arm.id"));
            string id = armId ?? "graph:" + node.NodeId;
            if (!ids.TryAdd(node.NodeId, id))
                ambiguousIds.Add(node.NodeId);

            string? armType = node.Properties.GetValueOrDefault("arm.type");
            OperationalDependencyCriticality criticality = inventoryOverlay
                ? OperationalDependencyCriticality.Unspecified
                : Named<OperationalDependencyCriticality>(node.Properties.GetValueOrDefault(CriticalityProperty))
                    ?? OperationalDependencyCriticality.Unspecified;
            nodes.Add(new OperationalDependencyNode(id, string.IsNullOrWhiteSpace(node.Label) ? node.NodeId : node.Label,
                declaredKind ?? ClassifyNode(armType, node.Category), criticality));
        }

        foreach (string ambiguousId in ambiguousIds)
            ids.Remove(ambiguousId);

        foreach (GraphEdge edge in graph.Edges)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(edge.EdgeId) || !ids.TryGetValue(edge.FromNodeId, out string? from)
                || !ids.TryGetValue(edge.ToNodeId, out string? to))
            {
                continue;
            }

            OperationalDependencyKind? kind = OperationalDependencyRelationCatalog.Resolve(
                edge.EdgeType, edge.InferenceSource, allowArchitectureRelations: true);
            if (kind is null)
                continue;

            // The AS-050 overlay writes ObservedFact in a display property regardless of source row grade.
            // Do not use that property as factual provenance for native evidence or semantic declarations.
            ProvenanceKind? provenance = Named<ProvenanceKind>(edge.ProvenanceKind);
            OperationalDependencySemantics semantics = provenance is ProvenanceKind.HumanAssertion or ProvenanceKind.ObservedFact
                ? ReadSemantics(edge.Properties) : new();
            edges.Add(new OperationalDependencyEdge(from, to, kind.Value, semantics,
                new OperationalDependencyEvidence(source, edge.EdgeId, edge.EdgeType, provenance, edge.InferenceSource)));
        }

        // A malformed graph must not assign different meanings to the same native edge identifier.
        IEnumerable<OperationalDependencyEdge> unambiguous = edges.Distinct().GroupBy(edge => edge.Evidence.RecordKey,
                StringComparer.Ordinal).Where(group => group.Count() == 1).Select(group => group.First());
        return Build(scope, source, nodes, unambiguous);
    }

    internal static OperationalDependencyGraph? FromInventory(OperationalDependencyScope scope,
        AzureInventorySnapshotDetailReadModel snapshot, CancellationToken cancellationToken, string? publicAccessTarget = null,
        bool includeDnsLinkCatalog = false, string? dnsLinkId = null)
    {
        AzureInventorySnapshotRecord header = snapshot.Header;
        if (header.CaptureStatus is not (AzureInventoryCaptureStatus.Succeeded or AzureInventoryCaptureStatus.Partial))
            return null;

        OperationalDependencySnapshot source = new(OperationalDependencySource.AzureInventory,
            header.SnapshotId, header.CaptureVersion, header.CapturedUtc);
        HashSet<string> ids = new(StringComparer.Ordinal);
        List<OperationalDependencyNode> nodes = [];
        List<OperationalDependencyEdge> edges = [];
        foreach (AzureInventoryResourceRecord resource in snapshot.Resources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (resource.TenantId != scope.TenantId || resource.SnapshotId != header.SnapshotId)
                return null;

            string? id = AzureKey(resource.AzureResourceId);
            if (id is null)
                continue;

            ids.Add(id);
            int leafIndex = id.LastIndexOf('/');
            string label = leafIndex < 0 ? id[4..] : id[(leafIndex + 1)..];
            nodes.Add(new OperationalDependencyNode(id, label, ClassifyNode(resource.ResourceType),
                OperationalDependencyCriticality.Unspecified));
        }

        foreach (AzureInventoryResourceRelationshipReadModel relation in snapshot.Relationships)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // The repository optionally decorates a capture with current human assertions. They are not part of
            // the captured version. Do not cite them as pinned relationships or silently attach their semantics.
            if (relation.DeclaredConnectionId is not null || relation.ProvenanceKind == ProvenanceKind.HumanAssertion
                || !Enum.IsDefined(relation.ProvenanceKind))
            {
                continue;
            }

            OperationalDependencyKind? kind = OperationalDependencyRelationCatalog.Resolve(
                relation.RelationshipType, relation.InferenceSource, allowArchitectureRelations: false);
            if (kind is null || AzureKey(relation.FromAzureResourceId) is not { } from || !ids.Contains(from)
                || AzureKey(relation.ToAzureResourceId) is not { } to || !ids.Contains(to))
            {
                continue;
            }

            // Canonical inventory has a relationship natural key rather than an exposed row id.
            string key = string.Join('|', Uri.EscapeDataString(from[4..]), Uri.EscapeDataString(to[4..]),
                Uri.EscapeDataString(relation.RelationshipType), Uri.EscapeDataString(relation.InferenceSource ?? string.Empty));
            edges.Add(new OperationalDependencyEdge(from, to, kind.Value, new(),
                new OperationalDependencyEvidence(source, key, relation.RelationshipType, relation.ProvenanceKind, relation.InferenceSource)));
        }

        return Build(scope, source, nodes, edges, discovery: OperationalDependencyDiscovery.Read(snapshot),
            datastoreAccess: OperationalDatastorePublicAccessCapture.Read(source, snapshot, publicAccessTarget, cancellationToken),
            privateDnsLinks: OperationalPrivateDnsLinkCapture.Read(source, snapshot, includeDnsLinkCatalog, dnsLinkId, cancellationToken));
    }

    internal static OperationalDependencyGraph AttachArchitectureDeclarations(
        OperationalDependencyGraph inventory, OperationalDependencyGraph architecture)
    {
        if (inventory.Scope != architecture.Scope
            || inventory.Snapshot.Source != OperationalDependencySource.AzureInventory
            || architecture.Snapshot.Source != OperationalDependencySource.ArchitectureGraph)
        {
            throw new ArgumentException("Operational dependency sources do not match the requested projection scope.", nameof(architecture));
        }

        // Do not import captured or heuristic infrastructure from an older Architecture overlay. The current
        // inventory stays the captured source, and only authored topology declarations are added to it.
        OperationalDependencyEdge[] declared = architecture.Edges.Where(edge =>
            edge.Evidence.Provenance == ProvenanceKind.HumanAssertion
            || (edge.Kind == OperationalDependencyKind.Service
                && edge.Evidence.SourceRule == GraphEdgeInferenceSources.TopologyDependsOn)).ToArray();
        HashSet<string> referenced = new(declared.SelectMany(edge => new[] { edge.DependentId, edge.DependencyId }), StringComparer.Ordinal);
        return Build(inventory.Scope, inventory.Snapshot,
            inventory.Nodes.Concat(architecture.Nodes.Where(node => referenced.Contains(node.Id))),
            inventory.Edges.Concat(declared), architecture.Snapshot, inventory.Discovery, inventory.DatastoreAccess, inventory.PrivateDnsLinks);
    }

    private static OperationalDependencyGraph Build(OperationalDependencyScope scope, OperationalDependencySnapshot snapshot,
        IEnumerable<OperationalDependencyNode> nodes, IEnumerable<OperationalDependencyEdge> edges,
        OperationalDependencySnapshot? architectureDeclaration = null, OperationalDependencyDiscovery? discovery = null,
        IReadOnlyDictionary<string, OperationalDatastorePublicAccessCapture>? datastoreAccess = null,
        OperationalPrivateDnsLinkCapture? privateDnsLinks = null)
    {
        // Ambiguous duplicates must not silently manufacture criticality or a stronger kind. Multiple distinct
        // native evidence records are retained even when they describe the same endpoints.
        IEnumerable<OperationalDependencyNode> orderedNodes = nodes.GroupBy(node => node.Id, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(ResolveNode);
        IEnumerable<OperationalDependencyEdge> orderedEdges = edges.Distinct()
            .OrderBy(edge => edge.DependentId, StringComparer.Ordinal)
            .ThenBy(edge => edge.DependencyId, StringComparer.Ordinal)
            .ThenBy(edge => edge.Kind)
            .ThenBy(edge => edge.Evidence.Source.Source)
            .ThenBy(edge => edge.Evidence.RecordKey, StringComparer.Ordinal)
            .ThenBy(edge => edge.Evidence.RelationshipType, StringComparer.Ordinal)
            .ThenBy(edge => edge.Evidence.SourceRule, StringComparer.Ordinal)
            .ThenBy(edge => edge.Evidence.Provenance)
            .ThenBy(edge => edge.Semantics.Requirement)
            .ThenBy(edge => edge.Semantics.ActivationCondition, StringComparer.Ordinal)
            .ThenBy(edge => edge.Semantics.Alternative)
            .ThenBy(edge => edge.Semantics.AlternativeGroup, StringComparer.Ordinal);
        return new OperationalDependencyGraph(scope, snapshot, orderedNodes, orderedEdges, architectureDeclaration, discovery, datastoreAccess, privateDnsLinks);
    }

    private static OperationalDependencyNode ResolveNode(IGrouping<string, OperationalDependencyNode> group)
    {
        OperationalDependencyNode first = group.First();
        OperationalDependencyCriticality[] stated = group.Select(node => node.Criticality)
            .Where(criticality => criticality != OperationalDependencyCriticality.Unspecified).Distinct().ToArray();
        return new OperationalDependencyNode(first.Id, group.Select(node => node.Label).Min(StringComparer.Ordinal)!,
            group.All(node => node.Kind == first.Kind) ? first.Kind : OperationalDependencyNodeKind.Infrastructure,
            stated.Length == 1 ? stated[0] : OperationalDependencyCriticality.Unspecified);
    }

    private static OperationalDependencySemantics ReadSemantics(Dictionary<string, string> properties)
    {
        OperationalDependencyRequirement requirement = Named<OperationalDependencyRequirement>(
            properties.GetValueOrDefault(RequirementProperty)) ?? OperationalDependencyRequirement.Unspecified;
        OperationalDependencyAlternative alternative = Named<OperationalDependencyAlternative>(
            properties.GetValueOrDefault(AlternativeProperty)) ?? OperationalDependencyAlternative.Unspecified;
        string? condition = ReadValue(properties, ConditionProperty);
        string? group = ReadValue(properties, GroupProperty);

        if ((requirement == OperationalDependencyRequirement.Conditional) != (condition is not null))
            (requirement, condition) = (OperationalDependencyRequirement.Unspecified, null);
        if ((alternative != OperationalDependencyAlternative.Unspecified) != (group is not null))
            (alternative, group) = (OperationalDependencyAlternative.Unspecified, null);

        return new OperationalDependencySemantics(requirement, condition, alternative, group);
    }

    private static string? ReadValue(Dictionary<string, string> properties, string key)
    {
        string? value = properties.GetValueOrDefault(key)?.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static TEnum? Named<TEnum>(string? text) where TEnum : struct, Enum
    {
        return DefinedEnum.TryParse(text, ignoreCase: true, out TEnum value)
            && string.Equals(Enum.GetName(value), text, StringComparison.OrdinalIgnoreCase) ? value : null;
    }

    private static bool IsInventoryOverlay(GraphNode node) =>
        string.Equals(node.SourceType, ArchitectureInventoryGraphSourceTypes.AzureInventorySnapshot, StringComparison.Ordinal)
        || node.Properties.ContainsKey("inventory.snapshotId");

    private static string? AzureKey(string? raw)
    {
        string id = ArmResourceIdNormalizer.Normalize(raw);
        return id.Length > 1 && id.StartsWith('/') ? "arm:" + id : null;
    }

    private static bool IsTypeFamily(string armType, string family) =>
        armType.Equals(family, StringComparison.OrdinalIgnoreCase)
        || armType.StartsWith(family + "/", StringComparison.OrdinalIgnoreCase);

    private static OperationalDependencyNodeKind ClassifyNode(string? armType, string? nativeCategory = null)
    {
        if (armType is not null && (IsTypeFamily(armType, "Microsoft.Network/privateDnsZones")
            || IsTypeFamily(armType, "Microsoft.Network/dnsZones") || IsTypeFamily(armType, "Microsoft.Network/dnsResolvers")))
            return OperationalDependencyNodeKind.Dns;
        if (armType is not null && (armType.Equals("Microsoft.Web/sites", StringComparison.OrdinalIgnoreCase)
            || armType.Equals("Microsoft.App/containerApps", StringComparison.OrdinalIgnoreCase)))
        {
            return OperationalDependencyNodeKind.Application;
        }

        string category = armType is null ? nativeCategory ?? string.Empty : AzureInventoryTopologyCategory.Resolve(armType);
        return category switch
        {
            GraphTopologyCategories.Network => OperationalDependencyNodeKind.Network,
            GraphTopologyCategories.Identity => OperationalDependencyNodeKind.Identity,
            GraphTopologyCategories.Data or GraphTopologyCategories.Storage => OperationalDependencyNodeKind.Data,
            _ => OperationalDependencyNodeKind.Infrastructure,
        };
    }
}
