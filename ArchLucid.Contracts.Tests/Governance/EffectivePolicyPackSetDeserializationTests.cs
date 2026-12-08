using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.PolicyPacks;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class EffectivePolicyPackSetDeserializationTests
{
    [Fact]
    public void Deserialize_null_packs_yields_empty_list_not_null()
    {
        const string json = """
            {
              "packs": null
            }
            """;

        EffectivePolicyPackSet? result =
            JsonSerializer.Deserialize<EffectivePolicyPackSet>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Packs.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_packs_yields_empty_list_not_null()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "00000000-0000-0000-0000-000000000000"
            }
            """;

        EffectivePolicyPackSet? result =
            JsonSerializer.Deserialize<EffectivePolicyPackSet>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Packs.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_scope_ids_and_resolved_pack_entries()
    {
        const string json = """
            {
              "tenantId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "workspaceId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "projectId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "packs": [
                {
                  "policyPackId": "11111111-1111-1111-1111-111111111111",
                  "name": "Security baseline",
                  "version": "1.2.0",
                  "packType": "baseline",
                  "contentJson": "{\"keys\":[]}"
                }
              ]
            }
            """;

        EffectivePolicyPackSet? result =
            JsonSerializer.Deserialize<EffectivePolicyPackSet>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.TenantId.Should().Be(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"));
        result.WorkspaceId.Should().Be(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"));
        result.ProjectId.Should().Be(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"));
        result.Packs.Should().ContainSingle();
        result.Packs[0].Name.Should().Be("Security baseline");
        result.Packs[0].PackType.Should().Be("baseline");
        result.Packs[0].ContentJson.Should().Be("{\"keys\":[]}");
        result.Packs[0].QualityDimension.Should().BeNull();
    }
}
