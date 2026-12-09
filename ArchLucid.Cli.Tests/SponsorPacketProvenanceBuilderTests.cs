using System.Text.Json;

using ArchLucid.Cli.Commands;

using FluentAssertions;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SponsorPacketProvenanceBuilderTests
{
    [Fact]
    public void BuildJson_composes_audit_and_artifact_ids_without_payloads()
    {
        string audit = """{"auditEventIds":["evt-1","evt-2"]}""";
        string artifacts = """{"artifactIds":["art-9"]}""";

        string json = SponsorPacketProvenanceBuilder.BuildJson("run-abc", audit, artifacts);

        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        root.GetProperty("schema").GetString().Should().Be(SponsorPacketArtifactCatalog.ProvenanceSchema);
        root.GetProperty("runId").GetString().Should().Be("run-abc");
        JsonElement auditIds = root.GetProperty("auditEventIds");
        auditIds.GetArrayLength().Should().Be(2);
        auditIds[0].GetString().Should().Be("evt-1");
        auditIds[1].GetString().Should().Be("evt-2");

        JsonElement artifactIds = root.GetProperty("artifactIds");
        artifactIds.GetArrayLength().Should().Be(1);
        artifactIds[0].GetString().Should().Be("art-9");

        root.GetProperty("note").GetString().Should().Contain("Ids only");
        root.TryGetProperty("auditSample", out _).Should().BeFalse();
    }

    [Fact]
    public void BuildJson_malformed_audit_json_yields_empty_audit_event_ids()
    {
        string json = SponsorPacketProvenanceBuilder.BuildJson("run-x", "{not-json", """{"artifactIds":["a1"]}""");

        using JsonDocument doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("auditEventIds").GetArrayLength().Should().Be(0);
        doc.RootElement.GetProperty("artifactIds").GetArrayLength().Should().Be(1);
    }
}
