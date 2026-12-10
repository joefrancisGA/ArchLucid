using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathExplanationResultResponseDeserializationTests
{
    private static readonly Guid ExplanationId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid PathId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly DateTime CreatedUtc = DateTime.Parse(
        "2026-12-10T18:00:00Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private const string SucceededJson = """
        {
          "succeeded": true,
          "explanation": {
            "explanationId": "11111111-1111-1111-1111-111111111111",
            "pathId": "22222222-2222-2222-2222-222222222222",
            "executiveSummary": "public ingress reaches a key vault",
            "businessImpactHypotheses": null,
            "proposedRemediation": null,
            "citedEvidenceRefs": ["finding:ingress"],
            "provenanceKind": "simulator",
            "simulatorLabel": "lab",
            "createdUtc": "2026-12-10T18:00:00Z"
          }
        }
        """;

    [Fact]
    public void Deserialize_null_explanation_remains_null()
    {
        const string json = """
            {
              "succeeded": false,
              "explanation": null
            }
            """;

        SecurityEvidencePathExplanationResultResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResultResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Succeeded.Should().BeFalse();
        response.Explanation.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_failed_defaults()
    {
        const string json = "{}";

        SecurityEvidencePathExplanationResultResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResultResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call init setters, so the bool and nullable stay at their defaults.
        response!.Succeeded.Should().BeFalse();
        response.ErrorMessage.Should().BeNull();
        response.Explanation.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_failure_message_without_explanation()
    {
        const string json = """
            {
              "succeeded": false,
              "errorMessage": "path not found",
              "explanation": null
            }
            """;

        SecurityEvidencePathExplanationResultResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResultResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Succeeded.Should().BeFalse();
        response.ErrorMessage.Should().Be("path not found");
        response.Explanation.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_succeeded_explanation()
    {
        SecurityEvidencePathExplanationResultResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResultResponse>(SucceededJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertSucceededExplanation(response!);
    }

    [Fact]
    public void Deserialize_round_trips_succeeded_explanation()
    {
        SecurityEvidencePathExplanationResultResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResultResponse>(SucceededJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        SecurityEvidencePathExplanationResultResponse? restored =
            JsonSerializer.Deserialize<SecurityEvidencePathExplanationResultResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertSucceededExplanation(restored!);
    }

    private static void AssertSucceededExplanation(SecurityEvidencePathExplanationResultResponse response)
    {
        response.Succeeded.Should().BeTrue();
        // Omitted nullable error text stays null, and Default omits it on serialize.
        response.ErrorMessage.Should().BeNull();
        response.Explanation.Should().NotBeNull();
        response.Explanation!.ExplanationId.Should().Be(ExplanationId);
        response.Explanation.PathId.Should().Be(PathId);
        response.Explanation.ExecutiveSummary.Should().Be("public ingress reaches a key vault");
        // A JSON null list is coalesced to empty, and a null remediation object is replaced.
        response.Explanation.BusinessImpactHypotheses.Should().NotBeNull().And.BeEmpty();
        response.Explanation.ProposedRemediation.Should().NotBeNull();
        response.Explanation.ProposedRemediation.RecommendedChange.Should().BeEmpty();
        response.Explanation.ProposedRemediation.VerificationQueries.Should().NotBeNull().And.BeEmpty();
        response.Explanation.CitedEvidenceRefs.Should().Equal("finding:ingress");
        response.Explanation.ProvenanceKind.Should().Be("simulator");
        response.Explanation.SimulatorLabel.Should().Be("lab");
        response.Explanation.ModelOutputRejection.Should().BeNull();
        response.Explanation.CreatedUtc.Should().Be(CreatedUtc);
    }
}
