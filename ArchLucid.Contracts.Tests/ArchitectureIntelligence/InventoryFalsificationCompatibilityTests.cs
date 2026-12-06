using System.Text.Json;
using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Contracts.Tests.ArchitectureIntelligence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InventoryFalsificationCompatibilityTests
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Legacy_public_network_receipt_does_not_require_the_additive_shared_key_field()
    {
        const string legacy = """
            {"outcome":1,"coverage":"Explicit configuration only.","verification":{
            "cloudResourceId":"174e1a58-5df5-4d2e-9219-ec050ecfce93","outcome":2,
            "snapshotId":"58877742-23fe-4c6f-872c-7d5670d407c1","capturedUtc":"2026-12-01T12:00:00Z"}}
            """;

        var probe = Assert.IsType<InventoryFalsificationProbe>(
            JsonSerializer.Deserialize<InventoryFalsificationProbe>(legacy, Wire));
        Assert.Equal(InventoryFalsificationOutcome.Refuted, probe.Outcome);
        Assert.Equal(PublicNetworkAccessVerificationOutcome.Contradicted, probe.Verification?.Outcome);

        using var encoded = JsonDocument.Parse(JsonSerializer.Serialize(probe, Wire));
        Assert.False(encoded.RootElement.TryGetProperty("storageSharedKeyAccess", out _));
        Assert.Equal(2, encoded.RootElement.GetProperty("verification").GetProperty("outcome").GetInt32());
    }

    [Fact]
    public void Older_projection_does_not_reinterpret_an_additive_shared_key_receipt_as_public_network_proof()
    {
        const string newer = """
            {"outcome":1,"coverage":"Explicit Shared Key configuration only.","verification":null,
            "storageSharedKeyAccess":{"cloudResourceId":"174e1a58-5df5-4d2e-9219-ec050ecfce93",
            "outcome":2,"snapshotId":"58877742-23fe-4c6f-872c-7d5670d407c1","observedEnabled":true}}
            """;

        var legacy = Assert.IsType<LegacyProbe>(JsonSerializer.Deserialize<LegacyProbe>(newer, Wire));
        Assert.Equal(InventoryFalsificationOutcome.Refuted, legacy.Outcome);
        Assert.Equal("Explicit Shared Key configuration only.", legacy.Coverage);
        Assert.Null(legacy.Verification);
    }

    private sealed record LegacyProbe(
        InventoryFalsificationOutcome Outcome, string Coverage, PublicNetworkAccessVerification? Verification);
}
