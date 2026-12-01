using System.Text.Json;

using ArchLucid.Contracts.Alerts.Delivery;
using ArchLucid.Core.Alerts.Delivery;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Alerts;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AlertRoutingCriteriaMetadataTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Merge_replaces_or_clears_legacy_criteria_case_without_changing_other_metadata(bool replace)
    {
        const string metadata = """
            {"RoutingCriteria":{"tags":["previous"]},"label":"retain me","Label":"also retain"}
            """;
        AlertRoutingCriteria? replacement = replace ? new AlertRoutingCriteria { Tags = ["current"] } : null;

        string merged = AlertRoutingCriteriaMetadata.MergeIntoMetadata(metadata, replacement);
        AlertRoutingCriteria parsed = AlertRoutingCriteriaMetadata.Parse(merged);

        if (replace)
            parsed.Tags.Should().Equal("current");
        else
            parsed.Tags.Should().BeEmpty();

        using JsonDocument document = JsonDocument.Parse(merged);
        document.RootElement.GetProperty("label").GetString().Should().Be("retain me");
        document.RootElement.GetProperty("Label").GetString().Should().Be("also retain");
        document.RootElement.TryGetProperty("RoutingCriteria", out _).Should().BeFalse();
        document.RootElement.TryGetProperty("routingCriteria", out _).Should().Be(replace);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("\"legacy\"")]
    public void Parse_treats_non_object_metadata_as_empty_preferences(string metadataJson)
    {
        var criteria = AlertRoutingCriteriaMetadata.Parse(metadataJson);

        criteria.Tags.Should().BeEmpty();
        criteria.FindingTypes.Should().BeEmpty();
        criteria.Severities.Should().BeEmpty();
    }
}
