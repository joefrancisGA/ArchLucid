using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Posture;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ExaminationStateResolutionDeserializationTests
{
    [Fact]
    public void Deserialize_null_reason_text_yields_empty_string_not_null()
    {
        const string json = """
            {
              "state": 0,
              "reasonText": null
            }
            """;

        ExaminationStateResolution? result =
            JsonSerializer.Deserialize<ExaminationStateResolution>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ReasonText.Should().BeEmpty();
        result.State.Should().Be(PillarExaminationState.Examined);
    }

    [Fact]
    public void Deserialize_omitted_reason_text_yields_empty_string_not_null()
    {
        const string json = """
            {
              "state": 1
            }
            """;

        ExaminationStateResolution? result =
            JsonSerializer.Deserialize<ExaminationStateResolution>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ReasonText.Should().BeEmpty();
        result.State.Should().Be(PillarExaminationState.PartiallyExamined);
    }

    [Theory]
    [InlineData("{}", PillarExaminationState.Unavailable)]
    [InlineData("{\"state\":0}", PillarExaminationState.Examined)]
    [InlineData("{\"state\":1}", PillarExaminationState.PartiallyExamined)]
    [InlineData("{\"state\":2}", PillarExaminationState.NotExamined)]
    [InlineData("{\"state\":3}", PillarExaminationState.Unavailable)]
    public void Deserialize_state_defaults_to_unavailable_only_when_missing(
        string json, PillarExaminationState expected)
    {
        ExaminationStateResolution? result =
            JsonSerializer.Deserialize<ExaminationStateResolution>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.State.Should().Be(expected);
    }

    [Fact]
    public void Deserialize_round_trips_state_and_reason_text()
    {
        const string json = """
            {
              "state": 2,
              "reasonText": "No controls mapped for this pillar."
            }
            """;

        ExaminationStateResolution? result =
            JsonSerializer.Deserialize<ExaminationStateResolution>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.State.Should().Be(PillarExaminationState.NotExamined);
        result.ReasonText.Should().Be("No controls mapped for this pillar.");

        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ExaminationStateResolution? restored =
            JsonSerializer.Deserialize<ExaminationStateResolution>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.State.Should().Be(result.State);
        restored.ReasonText.Should().Be(result.ReasonText);
    }
}