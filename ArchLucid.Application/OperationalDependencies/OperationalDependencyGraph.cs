using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.OperationalDependencies;

public enum OperationalDependencyNodeKind
{
    Infrastructure, BusinessService, Application, Network, Identity, Dns, Data, ExternalIntegration,
}

public enum OperationalDependencyKind
{
    Service, NetworkAttachment, PrivateEndpointTarget, DnsConfiguration, Identity, Data, ExternalIntegration,
}

public enum OperationalDependencyRequirement { Unspecified, Required, Conditional }

public enum OperationalDependencyAlternative { Unspecified, Redundant, Primary, Standby }

public enum OperationalDependencyCriticality { Unspecified, Standard, Critical }

public enum OperationalDependencySource { ArchitectureGraph, AzureInventory }

public readonly record struct OperationalDependencyScope(Guid TenantId, Guid WorkspaceId, Guid ProjectId)
{
    internal bool IsComplete => TenantId != Guid.Empty && WorkspaceId != Guid.Empty && ProjectId != Guid.Empty;

    internal ScopeContext ToScopeContext() => new()
    {
        TenantId = TenantId,
        WorkspaceId = WorkspaceId,
        ProjectId = ProjectId,
    };
}

public readonly record struct OperationalArchitectureEvidencePin(Guid RunId, Guid GraphSnapshotId);

public sealed record OperationalDependencySnapshot(
    OperationalDependencySource Source, Guid SnapshotId, string? SourceVersion, DateTime? RecordedUtc);

/// <summary>The native relationship on this graph's pinned source, not an assertion of current or complete coverage.</summary>
public sealed record OperationalDependencyEvidence(OperationalDependencySnapshot Source, string RecordKey,
    string RelationshipType, ProvenanceKind? Provenance, string? SourceRule);

public sealed record OperationalDependencyNode(
    string Id, string Label, OperationalDependencyNodeKind Kind, OperationalDependencyCriticality Criticality);

/// <summary>Explicit annotations. A declared group does not prove availability, failover success or completeness.</summary>
public sealed record OperationalDependencySemantics(
    OperationalDependencyRequirement Requirement = OperationalDependencyRequirement.Unspecified,
    string? ActivationCondition = null,
    OperationalDependencyAlternative Alternative = OperationalDependencyAlternative.Unspecified,
    string? AlternativeGroup = null);

/// <summary>Direction is dependent to prerequisite. Even a documented edge need not be necessary.</summary>
public sealed record OperationalDependencyEdge(
    string DependentId, string DependencyId, OperationalDependencyKind Kind,
    OperationalDependencySemantics Semantics, OperationalDependencyEvidence Evidence);

/// <summary>A read-only projection of one scoped source version. This is not an analysis dependency or action graph.</summary>
public sealed class OperationalDependencyGraph
{
    private readonly ILookup<string, OperationalDependencyEdge> _outgoing;
    private readonly HashSet<string> _nodeIds;

    internal OperationalDependencyGraph(
        OperationalDependencyScope scope, OperationalDependencySnapshot snapshot,
        IEnumerable<OperationalDependencyNode> nodes, IEnumerable<OperationalDependencyEdge> edges,
        OperationalDependencySnapshot? architectureDeclaration = null, OperationalDependencyDiscovery? discovery = null,
        IReadOnlyDictionary<string, OperationalDatastorePublicAccessCapture>? datastoreAccess = null,
        OperationalPrivateDnsLinkCapture? privateDnsLinks = null)
    {
        Scope = scope;
        Discovery = discovery;
        DatastoreAccess = datastoreAccess;
        PrivateDnsLinks = privateDnsLinks;
        Snapshot = snapshot;
        Sources = architectureDeclaration is null
            ? Array.AsReadOnly(new[] { snapshot }) : Array.AsReadOnly(new[] { snapshot, architectureDeclaration });
        Nodes = Array.AsReadOnly(nodes.ToArray());
        Edges = Array.AsReadOnly(edges.ToArray());
        _nodeIds = new HashSet<string>(Nodes.Select(node => node.Id), StringComparer.Ordinal);
        _outgoing = Edges.ToLookup(edge => edge.DependentId, StringComparer.Ordinal);
    }

    public int SchemaVersion => 1;
    public OperationalDependencyScope Scope { get; }
    public OperationalDependencySnapshot Snapshot { get; }
    public IReadOnlyList<OperationalDependencySnapshot> Sources { get; }
    internal OperationalDependencyDiscovery? Discovery { get; }
    internal IReadOnlyDictionary<string, OperationalDatastorePublicAccessCapture>? DatastoreAccess { get; }
    internal OperationalPrivateDnsLinkCapture? PrivateDnsLinks { get; }
    public IReadOnlyList<OperationalDependencyNode> Nodes { get; }
    public IReadOnlyList<OperationalDependencyEdge> Edges { get; }

    /// <summary>
    /// Returns recorded edges navigable from a known node, including cycles and inactive/unknown conditions.
    /// Does not infer direct edges, evaluate conditions, or determine whether an outage would propagate.
    /// </summary>
    public IReadOnlyList<OperationalDependencyEdge>? TraceDependencies(
        string dependentId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dependentId);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_nodeIds.Contains(dependentId))
            return null;

        HashSet<string> visited = new(StringComparer.Ordinal) { dependentId };
        Queue<string> pending = new();
        pending.Enqueue(dependentId);
        List<OperationalDependencyEdge> reached = [];
        while (pending.TryDequeue(out string? current))
        {
            foreach (OperationalDependencyEdge edge in _outgoing[current])
            {
                cancellationToken.ThrowIfCancellationRequested();
                reached.Add(edge);
                if (visited.Add(edge.DependencyId))
                    pending.Enqueue(edge.DependencyId);
            }
        }

        return reached.AsReadOnly();
    }
}
