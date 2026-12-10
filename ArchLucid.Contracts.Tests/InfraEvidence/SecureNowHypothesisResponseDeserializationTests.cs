using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecureNowHypothesisResponseDeserializationTests
{
    private static readonly Guid HypothesisId = Guid.Parse("3f1c2a40-7b6e-4d11-9a20-6c5d4e3f2a10");

    private static readonly Guid FirstCitedPathId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid SecondCitedPathId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid CitedFindingId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private const string PopulatedJson = """
        {
          "hypothesisId": "3f1c2a40-7b6e-4d11-9a20-6c5d4e3f2a10",
          "kind": "shared-dependency",
          "status": "open",
          "reason": "two paths share a key vault",
          "pathConfidenceBand": "high",
          "citedPathIds": [
            "11111111-1111-1111-1111-111111111111",
            "22222222-2222-2222-2222-222222222222"
          ],
          "citedFindingIds": [
            "33333333-3333-3333-3333-333333333333"
          ],
          "evidenceReferences": [ "ev-1", "ev-2" ],
          "sharedDependencyNodeId": "node-kv",
          "dependentResourceIds": [ "res-a", "res-b" ]
        }
        """;

    [Fact]
    public void Deserialize_null_collections_yield_empty_lists_not_null()
    {
        const string json = """
            {
              "kind": "shared-dependency",
              "citedPathIds": null,
              "citedFindingIds": null,
              "evidenceReferences": null,
              "dependentResourceIds": null
            }
            """;

        SecureNowHypothesisResponse? hypothesis =
            JsonSerializer.Deserialize<SecureNowHypothesisResponse>(json, ContractJson.Default);

        hypothesis.Should().NotBeNull();
        hypothesis!.Kind.Should().Be("shared-dependency");
        hypothesis.CitedPathIds.Should().NotBeNull().And.BeEmpty();
        hypothesis.CitedFindingIds.Should().NotBeNull().And.BeEmpty();
        hypothesis.EvidenceReferences.Should().NotBeNull().And.BeEmpty();
        hypothesis.DependentResourceIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_defaults()
    {
        const string json = "{}";

        SecureNowHypothesisResponse? hypothesis =
            JsonSerializer.Deserialize<SecureNowHypothesisResponse>(json, ContractJson.Default);

        hypothesis.Should().NotBeNull();
        // Omitted properties never call init setters, so field initializers remain.
        hypothesis!.HypothesisId.Should().Be(Guid.Empty);
        hypothesis.Kind.Should().BeEmpty();
        hypothesis.Status.Should().BeEmpty();
        hypothesis.Reason.Should().BeEmpty();
        hypothesis.PathConfidenceBand.Should().BeEmpty();
        hypothesis.CitedPathIds.Should().NotBeNull().And.BeEmpty();
        hypothesis.CitedFindingIds.Should().NotBeNull().And.BeEmpty();
        hypothesis.EvidenceReferences.Should().NotBeNull().And.BeEmpty();
        hypothesis.DependentResourceIds.Should().NotBeNull().And.BeEmpty();
        hypothesis.SharedDependencyNodeId.Should().BeNull();
        hypothesis.SeparationDimension.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_kind_and_cited_id_order()
    {
        SecureNowHypothesisResponse? hypothesis =
            JsonSerializer.Deserialize<SecureNowHypothesisResponse>(PopulatedJson, ContractJson.Default);

        hypothesis.Should().NotBeNull();
        AssertPopulatedHypothesis(hypothesis!);
    }

    [Fact]
    public void Deserialize_round_trips_hypothesis_fields()
    {
        SecureNowHypothesisResponse? hypothesis =
            JsonSerializer.Deserialize<SecureNowHypothesisResponse>(PopulatedJson, ContractJson.Default);

        hypothesis.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(hypothesis, ContractJson.Default);
        SecureNowHypothesisResponse? restored =
            JsonSerializer.Deserialize<SecureNowHypothesisResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedHypothesis(restored!);
        restored.CitedPathIds.Should().Equal(hypothesis!.CitedPathIds);
        restored.CitedFindingIds.Should().Equal(hypothesis.CitedFindingIds);
        restored.EvidenceReferences.Should().Equal(hypothesis.EvidenceReferences);
        restored.DependentResourceIds.Should().Equal(hypothesis.DependentResourceIds);
    }

    private static void AssertPopulatedHypothesis(SecureNowHypothesisResponse hypothesis)
    {
        hypothesis.HypothesisId.Should().Be(HypothesisId);
        hypothesis.Kind.Should().Be("shared-dependency");
        hypothesis.Status.Should().Be("open");
        hypothesis.Reason.Should().Be("two paths share a key vault");
        hypothesis.PathConfidenceBand.Should().Be("high");
        hypothesis.CitedPathIds.Should().Equal(FirstCitedPathId, SecondCitedPathId);
        hypothesis.CitedFindingIds.Should().Equal(CitedFindingId);
        hypothesis.EvidenceReferences.Should().Equal("ev-1", "ev-2");
        hypothesis.SharedDependencyNodeId.Should().Be("node-kv");
        hypothesis.DependentResourceIds.Should().Equal("res-a", "res-b");
        // Omitted nullable stays null; Default also omits it on serialize.
        hypothesis.SeparationDimension.Should().BeNull();
    }
}
