using System.Text.Json;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

const string Family = "securenow-intended-reachability";
await Receipt.EmitAsync(args, "SecureNow", Family, "bounded-inventory-paths-v1", (fixture, scopeKey) =>
{
    JsonElement graphInput = fixture.GetProperty("evidence").GetProperty(scopeKey);
    var graph = new InventoryReachabilityPathGraphSnapshot
    {
        PublicIpArmIds = graphInput.GetProperty("starts").EnumerateArray().Select(v => v.GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase),
        ResourcesByArmId = graphInput.GetProperty("assets").EnumerateObject().ToDictionary(
            asset => asset.Name, asset => new AzureInventoryResourceRecord
            {
                AzureResourceId = asset.Name,
                ResourceType = asset.Value.GetString()!,
            }, StringComparer.OrdinalIgnoreCase),
        OutgoingEdges = graphInput.GetProperty("edges").EnumerateArray().Select(edge => new PrivilegePathEdge
        {
            FromNodeId = edge.GetProperty("from").GetString()!,
            ToNodeId = edge.GetProperty("to").GetString()!,
            EdgeType = edge.GetProperty("kind").GetString()!,
            ProvenanceKind = ProvenanceKind.DeterministicInference,
        }).GroupBy(edge => edge.FromNodeId, StringComparer.OrdinalIgnoreCase)
          .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase),
    };
    JsonElement options = fixture.GetProperty("configuration");
    var actual = IntendedReachabilityPathEnumerator.EnumerateWithLimits(graph, new PrivilegePathEngineOptions
    {
        MaxDepth = options.GetProperty("maxDepth").GetInt32(),
        MaxPaths = options.GetProperty("maxPaths").GetInt32(),
    });
    List<object> rows = [];
    foreach (ReachabilityPathCandidate candidate in actual.Candidates)
    {
        // Use the same source-finding identity as the production intended-reachability engine.
        var hops = ReachabilityPathMaterializer.BuildHopRecords(Guid.Empty, Guid.Empty, Guid.Empty, candidate.Hops);
        string id = Convert.ToHexStringLower(SecurityEvidencePathCanonicalHash.ComputeSha256(hops));
        rows.Add(new
        {
            family = Family, scopeKey, sourceId = id, identity = id,
            semantics = new
            {
                terminal = candidate.TerminalAssetNodeId,
                resourceType = candidate.TerminalResourceType,
                insufficientEvidence = candidate.HasInsufficientEvidenceHop,
                hopCount = candidate.Hops.Count,
            },
            provenance = candidate.Hops.Select(hop => $"graph-edge:{hop.FromNodeId}:{hop.EdgeType}:{hop.ToNodeId}")
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal),
        });
    }
    string[] limits = actual.LimitHits.Select(hit => hit.Kind.ToString()).Distinct().Order(StringComparer.Ordinal).ToArray();
    return Task.FromResult(limits.Length == 0
        ? new Receipt.Partition("complete", null, rows)
        : new Receipt.Partition("partial", "Search limits recorded: " + string.Join(", ", limits), rows));
});
