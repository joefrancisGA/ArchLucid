using System.Text.Json;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

const string Family = "securenow-cut-points";
await Receipt.EmitAsync(args, "SecureNow", Family, "cut-points-v1", (fixture, scopeKey) =>
{
    if (fixture.GetProperty("configuration").GetProperty("input").GetString() != "materialized-ranked-paths")
        throw new ArgumentException("Expected materialized fixture paths.");
    List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> paths = [];
    foreach (var input in fixture.GetProperty("evidence").GetProperty(scopeKey).EnumerateArray())
    {
        Guid id = input.GetProperty("id").GetGuid();
        var hops = input.GetProperty("hops").EnumerateArray().Select((hop, i) => new SecurityEvidencePathHopRecord
        {
            PathId = id,
            HopOrdinal = i + 1,
            FromNodeId = hop.GetProperty("from").GetString()!,
            ToNodeId = hop.GetProperty("to").GetString()!,
            EdgeType = hop.GetProperty("kind").GetString()!,
            EvidenceReference = hop.GetProperty("evidence").GetString()!,
            ProvenanceKind = ProvenanceKind.ObservedFact,
        }).ToArray();
        if (id == Guid.Empty || hops.Length == 0 || paths.Any(path => path.Path.PathId == id))
            throw new ArgumentException("Invalid fixture path.");
        paths.Add((new SecurityEvidencePathRecord { PathId = id }, hops));
    }

    var candidates = SecurityEvidenceCutPointAnalyzer.Analyze(paths, new Dictionary<Guid, string?>());
    return Task.FromResult(new Receipt.Partition("complete", null, candidates.Select((candidate, i) => (object)new
    {
        family = Family,
        scopeKey,
        sourceId = candidate.CutKey,
        identity = candidate.CutKey,
        semantics = new
        {
            kind = candidate.CutKind.ToString(),
            rankedPosition = i + 1,
            costClass = candidate.OperationalCostClass.ToString(),
            collapsedPaths = candidate.CollapsedPathIds.Order(),
            leverage = SecurityEvidenceCutPointConstants.ComputeLeverageScore(
                candidate.CollapsedPathIds.Count, candidate.OperationalCostClass),
        },
        provenance = candidate.EvidenceReferences.Order(StringComparer.Ordinal),
    }).ToArray()));
});
