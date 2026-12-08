using ArchLucid.Core.InfraEvidence.Temporal;
using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TemporalRecollectionImpactOrderingTests
{
    [Fact]
    public void Orders_terminal_hop_resources_before_earlier_hops()
    {
        Guid early = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid terminal = Guid.Parse("22222222-2222-2222-2222-222222222222");
        TemporalRequirement[] requirements =
        [
            new(early, "hop"),
            new(terminal, "hop"),
        ];
        Dictionary<Guid, int> ordinals = new()
        {
            [early] = 1,
            [terminal] = 3,
        };

        IReadOnlyList<TemporalRequirement> ordered =
            TemporalRecollectionImpactOrdering.OrderForImpact(requirements, ordinals);

        ordered[0].ResourceId.Should().Be(terminal);
        ordered[1].ResourceId.Should().Be(early);
    }
}