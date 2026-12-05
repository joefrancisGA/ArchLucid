using System.Security.Cryptography;
using System.Text;

using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Manifest.Sections;

namespace ArchLucid.Application.ArchitectureIntelligence;

/// <summary>
///     Projects publish-approved κ model components into committed manifest topology (TB-2352 lift).
/// </summary>
public static class ClosedLoopManifestTopologyMerger
{
    private const string ClosedLoopTopologyResourceTag = "ClosedLoopStrengthened";

    public static ClosedLoopManifestTopologyMergeResult MergePublishableTopology(
        ManifestDocument manifest,
        ArchitectureKnowledgeModel? model)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        if (model is null || model.Elements.Count == 0)
        {
            return new ClosedLoopManifestTopologyMergeResult();
        }

        TopologySection topology = manifest.Topology;
        Dictionary<string, string> elementIdToManifestNodeId = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> existingServiceNames = topology.Services
            .Select(static service => service.ServiceName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> existingDatastoreNames = topology.Datastores
            .Select(static datastore => datastore.DatastoreName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> existingNodeIds = topology.Services
            .Select(static service => service.ServiceId)
            .Concat(topology.Datastores.Select(static datastore => datastore.DatastoreId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> collidingLegacyNodeIds = FindCollidingLegacyNodeIds(model.Elements);

        int mergedServiceCount = 0;
        int mergedDatastoreCount = 0;

        foreach (ArchitectureModelElement element in model.Elements)
        {
            if (element.LifecycleScope == ArchitectureLifecycleScope.CurrentState)
                continue;

            if (element.Kind is not (ArchitectureElementKind.Component or ArchitectureElementKind.DeploymentTopology))
                continue;

            if (TryMergeDatastore(
                    element,
                    topology,
                    existingDatastoreNames,
                    existingNodeIds,
                    collidingLegacyNodeIds,
                    elementIdToManifestNodeId))
            {
                mergedDatastoreCount++;
                continue;
            }

            if (TryMergeService(
                    element,
                    topology,
                    existingServiceNames,
                    existingNodeIds,
                    collidingLegacyNodeIds,
                    elementIdToManifestNodeId))
                mergedServiceCount++;
        }

        int mergedRelationshipCount = MergeDataFlowRelationships(model, topology, elementIdToManifestNodeId);

        if (mergedServiceCount > 0 || mergedDatastoreCount > 0 || mergedRelationshipCount > 0)
        {
            topology.Resources.Add(ClosedLoopTopologyResourceTag);
        }

        return new ClosedLoopManifestTopologyMergeResult
        {
            MergedServiceCount = mergedServiceCount,
            MergedDatastoreCount = mergedDatastoreCount,
            MergedRelationshipCount = mergedRelationshipCount,
        };
    }

    private static bool TryMergeService(
        ArchitectureModelElement element,
        TopologySection topology,
        HashSet<string> existingServiceNames,
        HashSet<string> existingNodeIds,
        HashSet<string> collidingLegacyNodeIds,
        Dictionary<string, string> elementIdToManifestNodeId)
    {
        if (existingServiceNames.Contains(element.Name))
        {
            ManifestService? existing = topology.Services
                .FirstOrDefault(service =>
                    string.Equals(service.ServiceName, element.Name, StringComparison.OrdinalIgnoreCase));

            if (existing is not null)
                elementIdToManifestNodeId[element.ElementId] = existing.ServiceId;

            return false;
        }

        string hint = BuildElementHint(element);
        ManifestService service = new()
        {
            ServiceId = CreateStableNodeId(element.ElementId, existingNodeIds, collidingLegacyNodeIds),
            ServiceName = element.Name,
            ServiceType = InferServiceType(hint),
            RuntimePlatform = InferRuntimePlatform(hint, asDatastore: false),
            Purpose = string.IsNullOrWhiteSpace(element.Description) ? null : element.Description.Trim(),
            Tags = [ClosedLoopTopologyResourceTag],
        };

        topology.Services.Add(service);
        existingServiceNames.Add(element.Name);
        existingNodeIds.Add(service.ServiceId);
        elementIdToManifestNodeId[element.ElementId] = service.ServiceId;

        return true;
    }

    private static bool TryMergeDatastore(
        ArchitectureModelElement element,
        TopologySection topology,
        HashSet<string> existingDatastoreNames,
        HashSet<string> existingNodeIds,
        HashSet<string> collidingLegacyNodeIds,
        Dictionary<string, string> elementIdToManifestNodeId)
    {
        string hint = BuildElementHint(element);

        if (!LooksLikeDatastore(hint))
            return false;

        if (existingDatastoreNames.Contains(element.Name))
        {
            ManifestDatastore? existing = topology.Datastores
                .FirstOrDefault(datastore =>
                    string.Equals(datastore.DatastoreName, element.Name, StringComparison.OrdinalIgnoreCase));

            if (existing is not null)
                elementIdToManifestNodeId[element.ElementId] = existing.DatastoreId;

            return false;
        }

        ManifestDatastore datastore = new()
        {
            DatastoreId = CreateStableNodeId(element.ElementId, existingNodeIds, collidingLegacyNodeIds),
            DatastoreName = element.Name,
            DatastoreType = InferDatastoreType(hint),
            RuntimePlatform = InferRuntimePlatform(hint, asDatastore: true),
            Purpose = string.IsNullOrWhiteSpace(element.Description) ? null : element.Description.Trim(),
        };

        topology.Datastores.Add(datastore);
        existingDatastoreNames.Add(element.Name);
        existingNodeIds.Add(datastore.DatastoreId);
        elementIdToManifestNodeId[element.ElementId] = datastore.DatastoreId;

        return true;
    }

    private static int MergeDataFlowRelationships(
        ArchitectureKnowledgeModel model,
        TopologySection topology,
        Dictionary<string, string> elementIdToManifestNodeId)
    {
        HashSet<string> existingRelationshipKeys = topology.Relationships
            .Select(static relationship => $"{relationship.SourceId}->{relationship.TargetId}:{relationship.RelationshipType}")
            .ToHashSet(StringComparer.Ordinal);

        int mergedCount = 0;

        foreach (ArchitectureModelElement element in model.Elements)
        {
            if (element.Kind != ArchitectureElementKind.DataFlow)
                continue;

            if (element.RelatedElementIds.Count < 2)
                continue;

            string sourceElementId = element.RelatedElementIds[0];
            string targetElementId = element.RelatedElementIds[1];

            if (!elementIdToManifestNodeId.TryGetValue(sourceElementId, out string? sourceId))
                continue;

            if (!elementIdToManifestNodeId.TryGetValue(targetElementId, out string? targetId))
                continue;

            RelationshipType relationshipType = InferRelationshipType(element);

            if (!Enum.IsDefined(relationshipType))
                continue;

            string relationshipKey = $"{sourceId}->{targetId}:{relationshipType}";

            if (existingRelationshipKeys.Contains(relationshipKey))
                continue;

            topology.Relationships.Add(new ManifestRelationship
            {
                RelationshipId = Guid.NewGuid().ToString("N"),
                SourceId = sourceId,
                TargetId = targetId,
                RelationshipType = relationshipType,
                Description = element.Description,
            });

            existingRelationshipKeys.Add(relationshipKey);
            mergedCount++;
        }

        return mergedCount;
    }

    private static string BuildElementHint(ArchitectureModelElement element)
    {
        string propertiesHint = string.Join(
            ' ',
            element.Properties.Values.Where(static value => !string.IsNullOrWhiteSpace(value)));

        return $"{element.Kind} {element.Name} {element.Description} {propertiesHint}";
    }

    private static string CreateStableNodeId(
        string elementId,
        HashSet<string> existingNodeIds,
        HashSet<string> collidingLegacyNodeIds)
    {
        string legacyNodeId = CreateLegacyStableNodeId(elementId);

        if (!collidingLegacyNodeIds.Contains(legacyNodeId) && !existingNodeIds.Contains(legacyNodeId))
            return legacyNodeId;

        string hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(elementId)));
        return $"{legacyNodeId}-{hash[..12]}";
    }

    private static HashSet<string> FindCollidingLegacyNodeIds(IEnumerable<ArchitectureModelElement> elements) =>
        elements
            .Where(static element =>
                element.LifecycleScope != ArchitectureLifecycleScope.CurrentState
                && element.Kind is ArchitectureElementKind.Component or ArchitectureElementKind.DeploymentTopology)
            .GroupBy(static element => CreateLegacyStableNodeId(element.ElementId), StringComparer.OrdinalIgnoreCase)
            .Where(static group =>
                group.Select(static element => element.ElementId)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Skip(1)
                    .Any())
            .Select(static group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string CreateLegacyStableNodeId(string elementId) =>
        $"cl-{elementId.Replace("-", string.Empty, StringComparison.Ordinal)}";

    private static bool LooksLikeDatastore(string hint)
    {
        string upper = hint.ToUpperInvariant();

        if (upper.Contains("DATASTORE", StringComparison.Ordinal))
            return true;

        if (upper.Contains("DATABASE", StringComparison.Ordinal) || upper.Contains(" DB ", StringComparison.Ordinal))
            return true;

        if ((upper.Contains("SQL", StringComparison.Ordinal)
             || InferNamedManagedRelationalPlatform(upper) != RuntimePlatform.Unknown)
            && !upper.Contains("API", StringComparison.Ordinal))
            return true;

        if (upper.Contains("BLOB", StringComparison.Ordinal)
            || upper.Contains("STORAGE ACCOUNT", StringComparison.Ordinal))
            return true;

        if (upper.Contains("CACHE", StringComparison.Ordinal) || upper.Contains("REDIS", StringComparison.Ordinal))
            return true;

        if (upper.Contains("COSMOS", StringComparison.Ordinal))
            return true;

        return false;
    }

    private static ServiceType InferServiceType(string hint)
    {
        string upper = hint.ToUpperInvariant();

        if (upper.Contains("API", StringComparison.Ordinal))
            return ServiceType.Api;

        if (upper.Contains("UI", StringComparison.Ordinal) || upper.Contains("WEB", StringComparison.Ordinal))
            return ServiceType.Ui;

        if (upper.Contains("WORKER", StringComparison.Ordinal) || upper.Contains("JOB", StringComparison.Ordinal))
            return ServiceType.Worker;

        if (upper.Contains("INTEGRATION", StringComparison.Ordinal) || upper.Contains("ADAPTER", StringComparison.Ordinal))
            return ServiceType.Integration;

        if (upper.Contains("SEARCH", StringComparison.Ordinal))
            return ServiceType.SearchService;

        return ServiceType.Unknown;
    }

    private static DatastoreType InferDatastoreType(string hint)
    {
        string upper = hint.ToUpperInvariant();

        if (upper.Contains("BLOB", StringComparison.Ordinal) || upper.Contains("OBJECT", StringComparison.Ordinal))
            return DatastoreType.Object;

        if (upper.Contains("CACHE", StringComparison.Ordinal) || upper.Contains("REDIS", StringComparison.Ordinal))
            return DatastoreType.Cache;

        if (upper.Contains("SEARCH", StringComparison.Ordinal)
            || upper.Contains("INDEX", StringComparison.Ordinal)
            || upper.Contains("VECTOR", StringComparison.Ordinal))
            return DatastoreType.Search;

        if (upper.Contains("NOSQL", StringComparison.Ordinal)
            || upper.Contains("DOCUMENT", StringComparison.Ordinal)
            || upper.Contains("COSMOS", StringComparison.Ordinal))
            return DatastoreType.NoSql;

        if (upper.Contains("SQL", StringComparison.Ordinal)
            || upper.Contains("RELATIONAL", StringComparison.Ordinal)
            || upper.Contains("DATABASE", StringComparison.Ordinal)
            || upper.Contains("DB", StringComparison.Ordinal)
            || InferNamedManagedRelationalPlatform(upper) != RuntimePlatform.Unknown)
            return DatastoreType.Sql;

        return DatastoreType.Unknown;
    }

    private static RuntimePlatform InferRuntimePlatform(string hint, bool asDatastore)
    {
        string upper = hint.ToUpperInvariant();

        if (asDatastore)
        {
            RuntimePlatform namedPlatform = InferNamedManagedRelationalPlatform(upper);
            if (namedPlatform != RuntimePlatform.Unknown)
                return namedPlatform;
        }

        if (upper.Contains("APP SERVICE", StringComparison.Ordinal)
            || upper.Contains("APPSERVICE", StringComparison.Ordinal)
            || upper.Contains("WEB APP", StringComparison.Ordinal))
            return RuntimePlatform.AppService;

        if (upper.Contains("FUNCTION", StringComparison.Ordinal) || upper.Contains("SERVERLESS", StringComparison.Ordinal))
            return RuntimePlatform.Functions;

        if (upper.Contains("AKS", StringComparison.Ordinal) || upper.Contains("KUBERNETES", StringComparison.Ordinal))
            return RuntimePlatform.Aks;

        if (upper.Contains("VM", StringComparison.Ordinal) || upper.Contains("VIRTUAL MACHINE", StringComparison.Ordinal))
            return RuntimePlatform.Vm;

        if (upper.Contains("CONTAINER APP", StringComparison.Ordinal))
            return RuntimePlatform.ContainerApps;

        if (upper.Contains("SQL", StringComparison.Ordinal) || upper.Contains("MANAGED INSTANCE", StringComparison.Ordinal))
            return RuntimePlatform.SqlServer;

        if (upper.Contains("REDIS", StringComparison.Ordinal))
            return RuntimePlatform.Redis;

        if (upper.Contains("BLOB", StringComparison.Ordinal) || upper.Contains("STORAGE", StringComparison.Ordinal))
            return RuntimePlatform.BlobStorage;

        if (asDatastore && upper.Contains("DATABASE", StringComparison.Ordinal))
            return RuntimePlatform.SqlServer;

        return RuntimePlatform.Unknown;
    }

    private static RuntimePlatform InferNamedManagedRelationalPlatform(string upper)
    {
        if (upper.Contains("CLOUD SQL", StringComparison.Ordinal))
            return RuntimePlatform.CloudSql;

        if (upper.Contains("AMAZON RDS", StringComparison.Ordinal)
            || upper.Contains("AWS RDS", StringComparison.Ordinal))
            return RuntimePlatform.Rds;

        return RuntimePlatform.Unknown;
    }

    private static RelationshipType InferRelationshipType(ArchitectureModelElement element)
    {
        string hint = BuildElementHint(element).ToUpperInvariant();

        if (hint.Contains("WRITE", StringComparison.Ordinal) || hint.Contains("PERSIST", StringComparison.Ordinal))
            return RelationshipType.WritesTo;

        if (hint.Contains("READ", StringComparison.Ordinal) || hint.Contains("QUERY", StringComparison.Ordinal))
            return RelationshipType.ReadsFrom;

        if (hint.Contains("PUBLISH", StringComparison.Ordinal))
            return RelationshipType.PublishesTo;

        if (hint.Contains("SUBSCRIBE", StringComparison.Ordinal))
            return RelationshipType.SubscribesTo;

        if (hint.Contains("EVENT", StringComparison.Ordinal))
            return RelationshipType.PublishesTo;

        if (hint.Contains("AUTH", StringComparison.Ordinal) || hint.Contains("TOKEN", StringComparison.Ordinal))
            return RelationshipType.AuthenticatesWith;

        return default;
    }
}

public sealed class ClosedLoopManifestTopologyMergeResult
{
    public int MergedServiceCount
    {
        get;
        init;
    }

    public int MergedDatastoreCount
    {
        get;
        init;
    }

    public int MergedRelationshipCount
    {
        get;
        init;
    }
}
