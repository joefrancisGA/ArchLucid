using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.AgentEvaluation;

using ArchLucid.AgentRuntime.Tests.Support;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Polly.Timeout;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AgentHandlerDegradedTraceRecorderTests
{
    [Fact]
    public async Task TryRecordAsync_persists_minimal_partial_trace()
    {
        CapturingAgentExecutionTraceRecorder traceRecorder = new();
        AgentTask task = new()
        {
            TaskId = "task-1",
            RunId = "run-1",
            AgentType = AgentType.Topology,
        };

        await AgentHandlerDegradedTraceRecorder.TryRecordAsync(
            traceRecorder,
            NullLogger.Instance,
            "run-1",
            task,
            AgentTypeKeys.Topology,
            AgentHandlerDegradationReasonCodes.HandlerTimeout,
            "Agent output degraded due to upstream LLM latency or circuit-open state; review run telemetry.",
            new TimeoutRejectedException(),
            "topology-v1",
            CancellationToken.None);

        traceRecorder.CallCount.Should().Be(1);
        CapturingAgentExecutionTraceRecorder.CapturedTraceCall call = traceRecorder.LastCall!;
        call.RunId.Should().Be("run-1");
        call.TaskId.Should().Be("task-1");
        call.AgentType.Should().Be(AgentType.Topology);
        call.SystemPrompt.Should().BeEmpty();
        call.UserPrompt.Should().BeEmpty();
        call.RawResponse.Should().Contain("degraded");
        call.ParseSucceeded.Should().BeFalse();
        call.ParsedResultJson.Should().BeNull();
        call.FailureReasonCode.Should().Be(AgentHandlerDegradationReasonCodes.HandlerTimeout);
        call.ModelDeploymentName.Should().Be(AgentExecutionTraceModelMetadata.DegradedHandlerDeploymentName);
        call.ModelVersion.Should().Be(AgentExecutionTraceModelMetadata.DegradedHandlerModelVersion);
        call.InputTokenCount.Should().Be(0);
        call.OutputTokenCount.Should().Be(0);
        call.PromptRepro.Should().NotBeNull();
        call.PromptRepro!.TemplateId.Should().Be(AgentTypeKeys.Topology);
        call.PromptRepro.TemplateVersion.Should().Be("topology-v1");
    }

    [Fact]
    public async Task TryRecordAsync_swallows_recorder_failures()
    {
        ThrowingAgentExecutionTraceRecorder traceRecorder = new();
        AgentTask task = new()
        {
            TaskId = "task-1",
            RunId = "run-1",
            AgentType = AgentType.Topology,
        };

        Func<Task> act = async () =>
            await AgentHandlerDegradedTraceRecorder.TryRecordAsync(
                traceRecorder,
                NullLogger.Instance,
                "run-1",
                task,
                AgentTypeKeys.Topology,
                AgentHandlerDegradationReasonCodes.CircuitOpen,
                "degraded",
                new InvalidOperationException("boom"),
                "default",
                CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TryRecordAsync_reserves_room_for_the_truncation_marker(bool emojiAtBoundary)
    {
        const int maxLength = 1024;
        const string marker = "...[truncated]";
        int budget = maxLength - marker.Length;
        string expectedPrefix = new('x', budget - (emojiAtBoundary ? 1 : 0));
        string message = expectedPrefix + (emojiAtBoundary ? "🚀" : "") + new string('y', 64);

        string? recorded = await RecordErrorAsync(message);

        Assert.Equal(expectedPrefix + marker, recorded);
        Assert.InRange(recorded!.Length, maxLength - 1, maxLength);
    }

    [Fact]
    public async Task TryRecordAsync_preserves_an_error_already_at_the_limit()
    {
        string message = new('x', 1024);

        Assert.Equal(message, await RecordErrorAsync(message));
    }

    private static async Task<string?> RecordErrorAsync(string error)
    {
        CapturingAgentExecutionTraceRecorder traceRecorder = new();
        AgentTask task = new() { TaskId = "task-1", RunId = "run-1", AgentType = AgentType.Topology };

        await AgentHandlerDegradedTraceRecorder.TryRecordAsync(
            traceRecorder,
            NullLogger.Instance,
            "run-1",
            task,
            AgentTypeKeys.Topology,
            AgentHandlerDegradationReasonCodes.CircuitOpen,
            "degraded",
            new InvalidOperationException(error),
            "default",
            CancellationToken.None);

        Assert.Equal(1, traceRecorder.CallCount);
        return traceRecorder.LastCall!.ErrorMessage;
    }

    private sealed class ThrowingAgentExecutionTraceRecorder : IAgentExecutionTraceRecorder
    {
        public Task RecordAsync(
            string runId,
            string taskId,
            AgentType agentType,
            string systemPrompt,
            string userPrompt,
            string rawResponse,
            string? parsedResultJson,
            bool parseSucceeded,
            string? errorMessage,
            AgentPromptReproMetadata? promptRepro = null,
            int? inputTokenCount = null,
            int? outputTokenCount = null,
            int? reasoningTokenCount = null,
            string? modelDeploymentName = null,
            string? modelVersion = null,
            bool isSimulatorExecution = false,
            string? failureReasonCode = null,
            float? completionTemperature = null,
            int? maxCompletionTokens = null,
            float? completionTopP = null,
            int attemptIndex = 0,
            CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("trace insert failed");
        }
    }
}
