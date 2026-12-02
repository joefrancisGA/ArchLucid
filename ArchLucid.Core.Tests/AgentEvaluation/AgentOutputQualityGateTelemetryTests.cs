using ArchLucid.Core.AgentEvaluation;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AgentEvaluation;

[Trait("Category", "Unit")]
public sealed class AgentOutputQualityGateTelemetryTests
{
    [Theory]
    [InlineData("Real", "real")]
    [InlineData("real", "real")]
    [InlineData("Simulator", "simulator")]
    [InlineData(null, "simulator")]
    [InlineData("", "simulator")]
    public void ResolveExecutionModeLabel_maps_real_and_simulator_modes(string? configuredMode, string expected)
    {
        AgentOutputQualityGateTelemetry.ResolveExecutionModeLabel(configuredMode).Should().Be(expected);
    }
}
