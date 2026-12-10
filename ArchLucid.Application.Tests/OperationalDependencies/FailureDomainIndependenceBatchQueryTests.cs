using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using FluentAssertions;

namespace ArchLucid.Application.Tests.OperationalDependencies;

public sealed class FailureDomainIndependenceBatchQueryTests
{
    [Fact]
    public void TryParseNodePairs_parses_pipe_delimited_pairs()
    {
        bool ok = FailureDomainIndependenceBatchQuery.TryParseNodePairs(
            "primary|standby,node-a|node-b",
            out IReadOnlyList<FailureDomainNodePair> pairs,
            out string? failure);

        ok.Should().BeTrue();
        failure.Should().BeNull();
        pairs.Should().HaveCount(2);
        pairs[0].PrimaryNodeId.Should().Be("primary");
        pairs[0].StandbyNodeId.Should().Be("standby");
    }
}