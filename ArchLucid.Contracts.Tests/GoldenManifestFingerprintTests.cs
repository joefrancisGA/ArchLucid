using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class GoldenManifestFingerprintTests
{
    [Fact]
    public void ComputeSha256Hex_is_deterministic_for_equivalent_manifest()
    {
        DateTime createdUtc = new(2026, 4, 21, 12, 0, 0, DateTimeKind.Utc);

        GoldenManifest a = new()
        {
            RunId = "run-a",
            SystemName = "Sys",
            Services = [],
            Datastores = [],
            Relationships = [],
            Governance = new ManifestGovernance(),
            Metadata = new ManifestMetadata { ManifestVersion = "v1-test", CreatedUtc = createdUtc }
        };

        GoldenManifest b = new()
        {
            RunId = "run-a",
            SystemName = "Sys",
            Services = [],
            Datastores = [],
            Relationships = [],
            Governance = new ManifestGovernance(),
            Metadata = new ManifestMetadata { ManifestVersion = "v1-test", CreatedUtc = createdUtc }
        };

        string ha = GoldenManifestFingerprint.ComputeSha256Hex(a);
        string hb = GoldenManifestFingerprint.ComputeSha256Hex(b);

        ha.Should().Be(hb);
        ha.Length.Should().Be(64);
    }

    [Fact]
    public void ComputeSha256Hex_throws_when_manifest_null()
    {
        Action act = () => GoldenManifestFingerprint.ComputeSha256Hex(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("manifest");
    }

    [Fact]
    public void ComputeSha256HexFromManifestJson_throws_when_json_null()
    {
        Action act = () => GoldenManifestFingerprint.ComputeSha256HexFromManifestJson(null!);

        act.Should().Throw<ArgumentException>().WithParameterName("manifestJson");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ComputeSha256HexFromManifestJson_throws_when_json_whitespace(string manifestJson)
    {
        Action act = () => GoldenManifestFingerprint.ComputeSha256HexFromManifestJson(manifestJson);

        act.Should().Throw<ArgumentException>().WithParameterName("manifestJson");
    }

    [Fact]
    public void ComputeSha256HexFromManifestJson_throws_when_deserialized_manifest_null()
    {
        Action act = () => GoldenManifestFingerprint.ComputeSha256HexFromManifestJson("null");

        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void ComputeSha256HexFromManifestJson_round_trips_stable_hex()
    {
        DateTime createdUtc = new(2026, 4, 21, 12, 0, 0, DateTimeKind.Utc);

        GoldenManifest manifest = new()
        {
            RunId = "run-json",
            SystemName = "Sys",
            Services = [],
            Datastores = [],
            Relationships = [],
            Governance = new ManifestGovernance(),
            Metadata = new ManifestMetadata { ManifestVersion = "v1-json", CreatedUtc = createdUtc }
        };

        string json = JsonSerializer.Serialize(manifest, ContractJson.Default);
        string fromJson = GoldenManifestFingerprint.ComputeSha256HexFromManifestJson(json);
        string direct = GoldenManifestFingerprint.ComputeSha256Hex(manifest);

        fromJson.Should().Be(direct);
    }

    [Fact]
    public void ComputeContentSha256Hex_ignores_run_identity_and_timestamps()
    {
        GoldenManifest a = new()
        {
            RunId = "run-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            SystemName = "Sys",
            Services = [],
            Datastores = [],
            Relationships = [],
            Governance = new ManifestGovernance { RiskClassification = "Low" },
            Metadata = new ManifestMetadata
            {
                ManifestVersion = "v1.0.0",
                ChangeDescription = "stable summary",
                CreatedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                DecisionTraceIds = ["aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"]
            }
        };

        GoldenManifest b = new()
        {
            RunId = "run-bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            SystemName = "Sys",
            Services = [],
            Datastores = [],
            Relationships = [],
            Governance = new ManifestGovernance { RiskClassification = "Low" },
            Metadata = new ManifestMetadata
            {
                ManifestVersion = "v1.0.0",
                ChangeDescription = "stable summary",
                CreatedUtc = new DateTime(2026, 7, 22, 12, 0, 0, DateTimeKind.Utc),
                DecisionTraceIds = ["bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"]
            }
        };

        string ha = GoldenManifestFingerprint.ComputeContentSha256Hex(a);
        string hb = GoldenManifestFingerprint.ComputeContentSha256Hex(b);

        ha.Should().Be(hb);
        ha.Length.Should().Be(64);
        GoldenManifestFingerprint.ComputeSha256Hex(a).Should().NotBe(GoldenManifestFingerprint.ComputeSha256Hex(b));
    }

    [Fact]
    public void ComputeContentSha256Hex_changes_when_system_name_changes()
    {
        GoldenManifest a = BaseContentManifest("Sys-A");
        GoldenManifest b = BaseContentManifest("Sys-B");

        GoldenManifestFingerprint.ComputeContentSha256Hex(a)
            .Should()
            .NotBe(GoldenManifestFingerprint.ComputeContentSha256Hex(b));
    }

    [Fact]
    public void ComputeContentSha256Hex_ignores_inventory_captured_utc()
    {
        GoldenManifest manifest = BaseContentManifest("Sys");
        CommittedArtifactInventoryFingerprintRow early = CreateInventoryRow(
            artifactName: "findings-snapshot",
            contentHashSha256: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            capturedUtc: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        CommittedArtifactInventoryFingerprintRow late = early with
        {
            CapturedUtc = new DateTime(2026, 10, 28, 6, 19, 0, DateTimeKind.Utc)
        };

        string withEarlyCapture = GoldenManifestFingerprint.ComputeContentSha256Hex(
            manifest,
            createTimePins: null,
            [early]);
        string withLateCapture = GoldenManifestFingerprint.ComputeContentSha256Hex(
            manifest,
            createTimePins: null,
            [late]);

        withEarlyCapture.Should().Be(withLateCapture);
        withEarlyCapture.Length.Should().Be(64);
    }

    [Fact]
    public void ComputeContentSha256Hex_ignores_inventory_content_hash()
    {
        GoldenManifest manifest = BaseContentManifest("Sys");
        DateTime capturedUtc = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        CommittedArtifactInventoryFingerprintRow left = CreateInventoryRow(
            artifactName: "findings-snapshot",
            contentHashSha256: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            capturedUtc: capturedUtc);
        CommittedArtifactInventoryFingerprintRow right = left with
        {
            ContentHashSha256 = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
        };

        string withLeftHash = GoldenManifestFingerprint.ComputeContentSha256Hex(
            manifest,
            createTimePins: null,
            [left]);
        string withRightHash = GoldenManifestFingerprint.ComputeContentSha256Hex(
            manifest,
            createTimePins: null,
            [right]);

        withLeftHash.Should().Be(withRightHash);
        withLeftHash.Length.Should().Be(64);
    }

    [Fact]
    public void ComputeContentSha256Hex_changes_when_inventory_artifact_name_changes()
    {
        GoldenManifest manifest = BaseContentManifest("Sys");
        DateTime capturedUtc = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        CommittedArtifactInventoryFingerprintRow findings = CreateInventoryRow(
            artifactName: "findings-snapshot",
            contentHashSha256: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            capturedUtc: capturedUtc);
        CommittedArtifactInventoryFingerprintRow decisionTrace = findings with
        {
            ArtifactName = "decision-trace"
        };

        GoldenManifestFingerprint.ComputeContentSha256Hex(manifest, createTimePins: null, [findings])
            .Should()
            .NotBe(GoldenManifestFingerprint.ComputeContentSha256Hex(manifest, createTimePins: null, [decisionTrace]));
    }

    [Fact]
    public void ComputeContentSha256Hex_changes_when_artifact_producer_changes()
    {
        GoldenManifest manifest = BaseContentManifest("Sys");
        CommittedArtifactInventoryFingerprintRow original = CreateInventoryRow(
            artifactName: "findings-snapshot",
            contentHashSha256: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            capturedUtc: new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        CommittedArtifactInventoryFingerprintRow alternate = original with { Producer = "EvidenceSnapshotService" };

        GoldenManifestFingerprint.ComputeContentSha256Hex(manifest, createTimePins: null, [original])
            .Should()
            .NotBe(GoldenManifestFingerprint.ComputeContentSha256Hex(manifest, createTimePins: null, [alternate]));
    }

    [Fact]
    public void ComputeContentSha256Hex_throws_when_manifest_null()
    {
        Action act = () => GoldenManifestFingerprint.ComputeContentSha256Hex(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("manifest");
    }

    [Fact]
    public void ComputeContentSha256Hex_throws_when_inventory_null()
    {
        GoldenManifest manifest = BaseContentManifest("Sys");

        Action act = () => GoldenManifestFingerprint.ComputeContentSha256Hex(
            manifest,
            createTimePins: null,
            committedArtifactInventory: null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("committedArtifactInventory");
    }

    [Fact]
    public void ComputeContentSha256HexFromManifestJson_round_trips_stable_hex()
    {
        GoldenManifest manifest = BaseContentManifest("Sys");
        string json = JsonSerializer.Serialize(manifest, ContractJson.Default);

        GoldenManifestFingerprint.ComputeContentSha256HexFromManifestJson(json)
            .Should()
            .Be(GoldenManifestFingerprint.ComputeContentSha256Hex(manifest));
    }

    private static GoldenManifest BaseContentManifest(string systemName)
    {
        return new GoldenManifest
        {
            RunId = "run-content",
            SystemName = systemName,
            Services = [],
            Datastores = [],
            Relationships = [],
            Governance = new ManifestGovernance(),
            Metadata = new ManifestMetadata
            {
                ManifestVersion = "v1.0.0",
                ChangeDescription = "summary",
                CreatedUtc = new DateTime(2026, 4, 21, 12, 0, 0, DateTimeKind.Utc)
            }
        };
    }

    private static CommittedArtifactInventoryFingerprintRow CreateInventoryRow(
        string artifactName,
        string contentHashSha256,
        DateTime capturedUtc)
    {
        return new CommittedArtifactInventoryFingerprintRow(
            artifactName,
            "application/vnd.archlucid.findings-snapshot+json",
            contentHashSha256,
            "ManifestFinalizationService",
            capturedUtc);
    }
}
