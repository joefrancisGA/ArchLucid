using System.Text.Json;
using ArchLucid.Decisioning.Services;

const string Family = "security-baseline";
await Receipt.EmitAsync(args, "ArchLucid", Family, "declared-controls-v1", async (fixture, scopeKey) =>
{
    if (fixture.GetProperty("configuration").GetProperty("allowEvidenceDiscovery").GetBoolean())
        throw new ArgumentException("Only materialized graph evidence is supported.");
    var graph = fixture.GetProperty("evidence").GetProperty(scopeKey)
        .Deserialize<GraphSnapshot>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
        ?? throw new ArgumentException("Expected the pinned graph.");
    var actual = await new SecurityBaselineFindingEngine().AnalyzeAsync(graph, null, CancellationToken.None);
    List<object> rows = [];
    foreach (Finding finding in actual)
    {
        var payload = (SecurityControlFindingPayload)finding.Payload!;
        if (string.IsNullOrWhiteSpace(payload.ControlId))
            throw new InvalidOperationException("The engine did not emit an authoritative control ID.");
        rows.Add(new
        {
            family = Family,
            scopeKey,
            sourceId = payload.ControlId,
            identity = payload.ControlId,
            semantics = new
            {
                severity = finding.Severity.ToString(),
                status = payload.Status,
                impact = payload.Impact,
                relatedNodeIds = finding.RelatedNodeIds.Order(StringComparer.Ordinal),
            },
            provenance = finding.EvidenceRefs.Concat(finding.RelatedNodeIds.Select(id => $"graph-node:{id}"))
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal),
        });
    }
    return new Receipt.Partition("complete", null, rows);
});
