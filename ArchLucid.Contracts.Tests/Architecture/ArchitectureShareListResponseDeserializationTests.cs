using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class ArchitectureShareListResponseDeserializationTests
{
    private static readonly Guid ArchitectureId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private const string PopulatedJson = """
        {
          "architectureId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
          "restrictToShares": true,
          "shares": [
            {
              "architectureId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "actorOid": "oid-admin",
              "role": "Admin",
              "grantedBy": "oid-owner",
              "grantedUtc": "2026-12-09T22:15:00Z",
              "rowVersionBase64": "AQID"
            },
            {
              "actorOid": "oid-viewer"
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_shares_yields_empty_list_not_null()
    {
        const string json = """
            {
              "shares": null
            }
            """;

        ArchitectureShareListResponse? result =
            JsonSerializer.Deserialize<ArchitectureShareListResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Shares.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_uses_empty_shares()
    {
        const string json = "{}";

        ArchitectureShareListResponse? result =
            JsonSerializer.Deserialize<ArchitectureShareListResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ArchitectureId.Should().Be(Guid.Empty);
        result.RestrictToShares.Should().BeFalse();
        result.Shares.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_share_rows_and_default_view_role()
    {
        ArchitectureShareListResponse? result =
            JsonSerializer.Deserialize<ArchitectureShareListResponse>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ArchitectureId.Should().Be(ArchitectureId);
        result.RestrictToShares.Should().BeTrue();
        result.Shares.Should().HaveCount(2);
        ArchitectureShareResponse admin = result.Shares[0];
        admin.ArchitectureId.Should().Be(ArchitectureId);
        admin.ActorOid.Should().Be("oid-admin");
        admin.Role.Should().Be(ArchitectureShareRoles.Admin);
        admin.GrantedBy.Should().Be("oid-owner");
        admin.GrantedUtc.Should().Be(ParseUtc("2026-12-09T22:15:00Z"));
        admin.RowVersionBase64.Should().Be("AQID");
        ArchitectureShareResponse viewer = result.Shares[1];
        viewer.ActorOid.Should().Be("oid-viewer");
        // Role initializes to View when the share row omits it.
        viewer.Role.Should().Be(ArchitectureShareRoles.View);
        viewer.GrantedBy.Should().BeEmpty();
        viewer.RowVersionBase64.Should().BeNull();
    }

    [Fact]
    public void Deserialize_round_trips_share_rows()
    {
        ArchitectureShareListResponse? result =
            JsonSerializer.Deserialize<ArchitectureShareListResponse>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ArchitectureShareListResponse? restored =
            JsonSerializer.Deserialize<ArchitectureShareListResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.ArchitectureId.Should().Be(result!.ArchitectureId);
        restored.RestrictToShares.Should().Be(result.RestrictToShares);
        restored.Shares.Should().HaveCount(2);
        restored.Shares[0].ActorOid.Should().Be(result.Shares[0].ActorOid);
        restored.Shares[0].Role.Should().Be(result.Shares[0].Role);
        restored.Shares[0].GrantedUtc.Should().Be(result.Shares[0].GrantedUtc);
        restored.Shares[0].RowVersionBase64.Should().Be(result.Shares[0].RowVersionBase64);
        restored.Shares[1].ActorOid.Should().Be(result.Shares[1].ActorOid);
        restored.Shares[1].Role.Should().Be(ArchitectureShareRoles.View);
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
