using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Repositories;

[Trait("Category", "Unit")]
public sealed class OperatorSavedViewRepositoryCoreTests
{
    [Fact]
    public void DeserializePayload_round_trips_valid_json()
    {
        const string json = """{"filters":{"q":"audit"}}""";

        var payload = OperatorSavedViewRepositoryCore.DeserializePayload(json);

        payload.Filters.Should().NotBeNull();
    }

    [Fact]
    public void DeserializePayload_throws_for_corrupt_json()
    {
        const string corruptJson = "{not-json";

        Action act = () => OperatorSavedViewRepositoryCore.DeserializePayload(corruptJson);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*corrupt*");
    }

    [Fact]
    public void DeserializePayload_throws_when_json_literal_is_null()
    {
        Action act = () => OperatorSavedViewRepositoryCore.DeserializePayload("null");

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*null*");
    }
}