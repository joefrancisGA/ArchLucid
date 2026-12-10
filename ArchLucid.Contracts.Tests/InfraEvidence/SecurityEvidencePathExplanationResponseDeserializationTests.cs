using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathExplanationResponseDeserializationTests
{
    private static readonly Guid ExplanationId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid PathId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly DateTime CreatedUtc = DateTime.Parse(
        "2026-12-10T18:00:00Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private const string PopulatedJson = """
        {
          "explanationId": "11111111-1111-1111-1111-111111111111",
          "pathId": "22222222-2222-2222-2222-222222222222",
          "executiveSummary": "public ingress reaches a key vault",
          "businessImpactHypotheses": ["customer data exposed"],
          "proposedRemediation": {
            "recommendedChange": "close the inbound rule",
            "recommendedChangeSource": "cut-point",
            "verificationQueries": null,
            "preconditions": null,
            "suggestedPatternKey": "close-nsg"
          },
          "citedEvidenceRefs": ["finding:ingress"],
          "provenanceKind": "simulator",
          "simulatorLabel": "lab",
          "createdUtc": "2026-12-10T18:00:00Z"
        }
        """;

    [Fact]
    public void Deserialize_null_business_impact_hypotheses_yields_empty_list_not_null()
    {
        const string json = """
            {
              "businessImpactHypotheses": null
            }
            """;

        SecurityEvidencePathExplanationResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.BusinessImpactHypotheses.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_cited_evidence_refs_yields_empty_list_not_null()
    {
        const string json = """
            {
              "citedEvidenceRefs": null
            }
            """;

        SecurityEvidencePathExplanationResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.CitedEvidenceRefs.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_proposed_remediation_yields_non_null_remediation_not_null()
    {
        const string json = """
            {
              "proposedRemediation": null
            }
            """;

        SecurityEvidencePathExplanationResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // The init setter replaces a JSON null with a new remediation object.
        response!.ProposedRemediation.Should().NotBeNull();
        response.ProposedRemediation.RecommendedChange.Should().BeEmpty();
        response.ProposedRemediation.VerificationQueries.Should().NotBeNull().And.BeEmpty();
        response.ProposedRemediation.Preconditions.Should().NotBeNull().And.BeEmpty();
        response.ProposedRemediation.SuggestedPatternKey.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_explanation_defaults()
    {
        const string json = "{}";

        SecurityEvidencePathExplanationResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call init setters, so field initializers remain.
        response!.ExplanationId.Should().Be(Guid.Empty);
        response.PathId.Should().Be(Guid.Empty);
        response.ExecutiveSummary.Should().BeEmpty();
        response.BusinessImpactHypotheses.Should().NotBeNull().And.BeEmpty();
        response.ProposedRemediation.Should().NotBeNull();
        response.ProposedRemediation.RecommendedChange.Should().BeEmpty();
        response.CitedEvidenceRefs.Should().NotBeNull().And.BeEmpty();
        response.ProvenanceKind.Should().BeEmpty();
        response.SimulatorLabel.Should().BeNull();
        response.ModelOutputRejection.Should().BeNull();
        response.CreatedUtc.Should().Be(default(DateTime));
    }

    [Fact]
    public void Deserialize_preserves_explanation_and_remediation()
    {
        SecurityEvidencePathExplanationResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPopulatedExplanation(response!);
    }

    [Fact]
    public void Deserialize_round_trips_explanation()
    {
        SecurityEvidencePathExplanationResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        SecurityEvidencePathExplanationResponse? restored =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedExplanation(restored!);
    }

    private static void AssertPopulatedExplanation(SecurityEvidencePathExplanationResponse response)
    {
        response.ExplanationId.Should().Be(ExplanationId);
        response.PathId.Should().Be(PathId);
        response.ExecutiveSummary.Should().Be("public ingress reaches a key vault");
        response.BusinessImpactHypotheses.Should().Equal("customer data exposed");
        response.ProposedRemediation.RecommendedChange.Should().Be("close the inbound rule");
        response.ProposedRemediation.RecommendedChangeSource.Should().Be("cut-point");
        // A JSON null list is coalesced to empty, and Default omits it on the way back out.
        response.ProposedRemediation.VerificationQueries.Should().NotBeNull().And.BeEmpty();
        response.ProposedRemediation.Preconditions.Should().NotBeNull().And.BeEmpty();
        response.ProposedRemediation.SuggestedPatternKey.Should().Be("close-nsg");
        response.CitedEvidenceRefs.Should().Equal("finding:ingress");
        response.ProvenanceKind.Should().Be("simulator");
        response.SimulatorLabel.Should().Be("lab");
        response.ModelOutputRejection.Should().BeNull();
        response.CreatedUtc.Should().Be(CreatedUtc);
    }
}
