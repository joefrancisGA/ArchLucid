using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class ActorSetDeserializationTests
{
    [Fact]
    public void Incomplete_actor_set_keeps_valid_provenance_views_without_admitting()
    {
        ActorDescriptor inferred = new() { Origin = ActorOrigin.Inferred };
        ActorDescriptor asserted = new() { Origin = ActorOrigin.Asserted };
        ActorSet actorSet = new() { Actors = [null!, inferred, asserted] };

        actorSet.MeetsAdmissionMinimum.Should().BeFalse();
        actorSet.InferredActors.Should().ContainSingle().Which.Should().BeSameAs(inferred);
        actorSet.AssertedActors.Should().ContainSingle().Which.Should().BeSameAs(asserted);
    }

    [Fact]
    public void Deserialize_null_actors_yields_empty_list_not_null()
    {
        const string json = """
            {
              "actors": null
            }
            """;

        ActorSet actorSet = JsonSerializer.Deserialize<ActorSet>(json, ContractJson.Default)!;

        actorSet.Actors.Should().NotBeNull().And.BeEmpty();
        actorSet.MeetsAdmissionMinimum.Should().BeFalse();
    }
}
