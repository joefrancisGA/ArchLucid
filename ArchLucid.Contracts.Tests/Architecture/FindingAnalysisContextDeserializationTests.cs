using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class FindingAnalysisContextDeserializationTests
{
    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "enabledPolicyPackIds": null,
              "requiredFindingCategories": null,
              "requiredEngineTypes": null,
              "evidencePins": null
            }
            """;

        FindingAnalysisContext? result =
            JsonSerializer.Deserialize<FindingAnalysisContext>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.EnabledPolicyPackIds.Should().NotBeNull().And.BeEmpty();
        result.RequiredFindingCategories.Should().NotBeNull().And.BeEmpty();
        result.RequiredEngineTypes.Should().NotBeNull().And.BeEmpty();
        result.EvidencePins.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_context_preserves_distinct_provider_pins()
    {
        const string json = """
            {
              "hasCreateTimeEvidencePinCommitment": true,
              "evidencePins": [
                {
                  "provider": "AWS",
                  "packageId": "10000000-0000-0000-0000-000000000001",
                  "collectionUtc": "2026-10-15T01:00:00Z"
                },
                {
                  "provider": "GCP",
                  "packageId": "10000000-0000-0000-0000-000000000002",
                  "collectionUtc": "2026-10-15T02:00:00Z"
                }
              ]
            }
            """;

        FindingAnalysisContext context =
            JsonSerializer.Deserialize<FindingAnalysisContext>(json, ContractJson.CamelCaseCompact)!;

        context.HasCreateTimeEvidencePinCommitment.Should().BeTrue();
        context.EvidencePin.Should().BeNull();
        context.EvidencePins.Should().HaveCount(2);
        EvidencePackagePin aws = context.EvidencePins.Should().ContainSingle(p => p.Provider == "AWS").Which;
        aws.PackageId.Should().Be(Guid.Parse("10000000-0000-0000-0000-000000000001"));
        aws.CollectionUtc.Should().Be(new DateTime(2026, 10, 15, 1, 0, 0, DateTimeKind.Utc));
        EvidencePackagePin gcp = context.EvidencePins.Should().ContainSingle(p => p.Provider == "GCP").Which;
        gcp.PackageId.Should().Be(Guid.Parse("10000000-0000-0000-0000-000000000002"));
        gcp.CollectionUtc.Should().Be(new DateTime(2026, 10, 15, 2, 0, 0, DateTimeKind.Utc));
    }
}
