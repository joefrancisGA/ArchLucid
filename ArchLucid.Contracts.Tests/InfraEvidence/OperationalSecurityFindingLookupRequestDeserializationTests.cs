using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class OperationalSecurityFindingLookupRequestDeserializationTests
{
    private const string PopulatedJson = """
        {
          "sourceSystem": "defender",
          "sourceFindingIds": [
            "finding-1",
            "finding-2"
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_source_finding_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "sourceSystem": "defender",
              "sourceFindingIds": null
            }
            """;

        OperationalSecurityFindingLookupRequest? request =
            JsonSerializer.Deserialize<OperationalSecurityFindingLookupRequest>(json, ContractJson.Default);

        request.Should().NotBeNull();
        request!.SourceSystem.Should().Be("defender");
        request.SourceFindingIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_source_system_and_ids()
    {
        const string json = "{}";

        OperationalSecurityFindingLookupRequest? request =
            JsonSerializer.Deserialize<OperationalSecurityFindingLookupRequest>(json, ContractJson.Default);

        request.Should().NotBeNull();
        // SourceSystem initializes to empty. Omitted ids never call the init setter.
        request!.SourceSystem.Should().BeEmpty();
        request.SourceFindingIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_source_system_and_finding_id_order()
    {
        OperationalSecurityFindingLookupRequest? request =
            JsonSerializer.Deserialize<OperationalSecurityFindingLookupRequest>(PopulatedJson, ContractJson.Default);

        request.Should().NotBeNull();
        AssertPopulatedRequest(request!);
    }

    [Fact]
    public void Deserialize_round_trips_source_system_and_finding_ids()
    {
        OperationalSecurityFindingLookupRequest? request =
            JsonSerializer.Deserialize<OperationalSecurityFindingLookupRequest>(PopulatedJson, ContractJson.Default);

        request.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(request, ContractJson.Default);
        OperationalSecurityFindingLookupRequest? restored =
            JsonSerializer.Deserialize<OperationalSecurityFindingLookupRequest>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedRequest(restored!);
        restored.SourceFindingIds.Should().Equal(request!.SourceFindingIds);
    }

    private static void AssertPopulatedRequest(OperationalSecurityFindingLookupRequest request)
    {
        request.SourceSystem.Should().Be("defender");
        request.SourceFindingIds.Should().Equal("finding-1", "finding-2");
    }
}
