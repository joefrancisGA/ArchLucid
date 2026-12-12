using System.Text.Json;

using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class ReReviewScopeDeserializationTests
{
    private const string PopulatedScopeJson = """
        {
          "affectedElementIds": ["elem-1", "elem-2"],
          "includeGlobalInvariantChecks": false,
          "fullReReview": true,
          "trigger": 9
        }
        """;

    [Fact]
    public void Deserialize_null_affected_element_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "affectedElementIds": null
            }
            """;

        ReReviewScope? scope = Deserialize(json);

        scope.Should().NotBeNull();
        scope!.AffectedElementIds.Should().NotBeNull().And.BeEmpty();
        scope.IncludeGlobalInvariantChecks.Should().BeTrue();
    }

    [Fact]
    public void Deserialize_ignores_unknown_properties()
    {
        const string json = """
            {
              "affectedElementIds": [],
              "unexpectedField": "ignored"
            }
            """;

        ReReviewScope? scope = Deserialize(json);

        scope.Should().NotBeNull();
        scope!.AffectedElementIds.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_construction_defaults()
    {
        ReReviewScope? scope = Deserialize("{}");

        scope.Should().NotBeNull();
        // Omitted members never call the setters, so the field and property initializers remain.
        scope!.AffectedElementIds.Should().NotBeNull().And.BeEmpty();
        scope.IncludeGlobalInvariantChecks.Should().BeTrue();
        scope.FullReReview.Should().BeFalse();
        scope.Trigger.Should().BeNull();
    }

    [Fact]
    public void Deserialize_null_trigger_stays_null()
    {
        const string json = """
            {
              "trigger": null
            }
            """;

        ReReviewScope? scope = Deserialize(json);

        scope.Should().NotBeNull();
        scope!.Trigger.Should().BeNull();
    }

    [Fact]
    public void Deserialize_null_bool_properties_throw()
    {
        const string includeNull = """
            {
              "includeGlobalInvariantChecks": null
            }
            """;
        const string fullNull = """
            {
              "fullReReview": null
            }
            """;

        // These flags are non-nullable, so a present JSON null is not coalesced into the initializer.
        Action include = () => Deserialize(includeNull);
        Action full = () => Deserialize(fullNull);

        include.Should().Throw<JsonException>();
        full.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_round_trips_populated_scope()
    {
        ReReviewScope? scope = Deserialize(PopulatedScopeJson);

        scope.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(scope, ContractJson.Default);
        ReReviewScope? restored = Deserialize(roundTrip);

        restored.Should().NotBeNull();
        restored!.AffectedElementIds.Should().Equal("elem-1", "elem-2");
        restored.IncludeGlobalInvariantChecks.Should().BeFalse();
        restored.FullReReview.Should().BeTrue();
        // Default has no string-enum converter, so the trigger survives as its numeric value.
        restored.Trigger.Should().Be(ReReviewTrigger.EvidenceAdded);
    }

    private static ReReviewScope? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<ReReviewScope>(json, ContractJson.Default);
    }
}
