using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Agents;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AgentExecuteIdempotentResultIndexTests
{
    [Fact]
    public void BuildLatestByTaskId_returns_last_row_per_task_id()
    {
        AgentResult first = new() { TaskId = "task-1", RunId = "run-1", AgentType = AgentType.Topology, Claims = ["first"] };
        AgentResult second = new() { TaskId = "task-1", RunId = "run-1", AgentType = AgentType.Topology, Claims = ["second"] };
        AgentResult other = new() { TaskId = "task-2", RunId = "run-1", AgentType = AgentType.Cost, Claims = ["other"] };

        IReadOnlyDictionary<string, AgentResult> index =
            AgentExecuteIdempotentResultIndex.BuildLatestByTaskId([first, second, other]);

        index.Should().HaveCount(2);
        index["task-1"].Claims.Should().Contain("second");
        index["task-2"].Claims.Should().Contain("other");
    }

    [Fact]
    public void BuildLatestByTaskId_uses_repository_sequence_even_when_timestamps_disagree()
    {
        DateTime timestamp = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        AgentResult firstPersisted = new() { TaskId = "task-1", ResultId = "first", CreatedUtc = timestamp };
        AgentResult lastPersisted = new() { TaskId = "task-1", ResultId = "last", CreatedUtc = timestamp.AddMinutes(-1) };

        IReadOnlyDictionary<string, AgentResult> index =
            AgentExecuteIdempotentResultIndex.BuildLatestByTaskId([firstPersisted, lastPersisted]);

        index["task-1"].Should().BeSameAs(lastPersisted);
    }
}
