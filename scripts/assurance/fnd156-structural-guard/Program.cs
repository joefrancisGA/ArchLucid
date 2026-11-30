using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

if (args.Length is < 1 or > 2)
    throw new ArgumentException("Provide the reviewed symbolic fixture and an optional native result file.");
using JsonDocument fixture = JsonDocument.Parse(File.ReadAllBytes(args[0]),
    new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 16 });
JsonElement root = fixture.RootElement;
if (root.GetProperty("scope").GetString() != "fnd156-synthetic-authorization" || root.GetProperty("schemaVersion").GetInt32() != 1)
    throw new InvalidOperationException("This guard fixture must be symbolic and versioned.");

var snapshot = Guid.Parse("11111111-0000-0000-0000-000000000000");
var pathId = Guid.Parse("22222222-0000-0000-0000-000000000000");
var tenant = Guid.Parse("33333333-0000-0000-0000-000000000000");
var header = new SecurityEvidencePathRecord { TenantId = tenant, SnapshotId = snapshot, PathId = pathId,
    PathKind = PathKind.Privilege, PathConfidenceBand = PathConfidenceBand.Confirmed };

int count = 0;
foreach (string world in new[] { "incompatible-identity", "verified-handoff" })
{
    JsonElement slice = root.GetProperty("worlds").EnumerateArray()
        .Single(x => x.GetProperty("id").GetString() == world).GetProperty("frames")[0].GetProperty("transitions");
    SecurityEvidencePathHopRecord[] hops = slice.EnumerateArray().Select((edge, index) => new SecurityEvidencePathHopRecord
    {
        PathId = pathId,
        TenantId = tenant,
        FromNodeId = edge.GetProperty("from").GetString()!,
        ToNodeId = edge.GetProperty("to").GetString()!,
        EdgeType = "symbolic-transition",
        HopOrdinal = index + 1,
        ProvenanceKind = ProvenanceKind.ObservedFact,
        HopConfidenceBand = edge.GetProperty("individualConfidence").GetString() == "confirmed"
            ? PathConfidenceBand.Confirmed : throw new InvalidOperationException("Expected individual confidence evidence."),
        EvidenceReference = "fixture-" + edge.GetProperty("id").GetString(),
    }).ToArray();

    // This primitive can materialize both shapes. It does not take predecessor principal or permit state.
    // The separate symbolic oracle must withhold whole-chain authority for the incompatible pair.
    var materialized = SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);
    if (materialized.Path.PathConfidenceBand != PathConfidenceBand.Confirmed || materialized.Hops.Count != 2)
        throw new InvalidOperationException($"Structural confidence changed for {world}.");
    count++;
}
Console.WriteLine($"{count} native structural fixtures matched. Structural confidence did not establish whole-chain authorization.");

var reportCases = NativeReportBoundaryAssurance.Run();
Console.WriteLine($"{reportCases.Count} native report boundary cases matched.");
if (args.Length == 2)
{
    var result = new
    {
        SchemaVersion = 1,
        Scope = "fnd156-native-boundaries",
        StructuralFixturesChecked = count,
        ReportCases = reportCases,
        PipelineReceiptsProduced = 0,
        PromotionAuthorized = false,
    };
    File.WriteAllText(args[1], JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    }) + Environment.NewLine);
}
