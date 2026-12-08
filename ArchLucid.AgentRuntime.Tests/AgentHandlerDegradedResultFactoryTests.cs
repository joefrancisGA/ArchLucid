using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AgentHandlerDegradedResultFactoryTests
{
    [Fact]
    public void Create_sets_zero_confidence_and_degradation_reason_without_prompt_content()
    {
        AgentTask task = new()
        {
            TaskId = "task-1",
            RunId = "run-1",
            AgentType = AgentType.Topology,
        };

        const string operatorMessage =
            "Agent output degraded due to upstream LLM latency or circuit-open state; review run telemetry.";

        AgentResult result = AgentHandlerDegradedResultFactory.Create(
            "run-1",
            task,
            AgentHandlerDegradationReasonCodes.HandlerTimeout,
            operatorMessage);

        result.RunId.Should().Be("run-1");
        result.TaskId.Should().Be("task-1");
        result.AgentType.Should().Be(AgentType.Topology);
        result.Confidence.Should().Be(0);
        result.DegradationReasonCode.Should().Be(AgentHandlerDegradationReasonCodes.HandlerTimeout);
        result.Claims.Should().ContainSingle(operatorMessage);
        result.EvidenceRefs.Should().BeEmpty();
        result.Findings.Should().BeEmpty();
    }
}
